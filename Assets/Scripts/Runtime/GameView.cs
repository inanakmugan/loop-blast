using System;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The root of the code-built view. Routes simulation events to the sub-view
    /// that owns them, refreshes the continuous parts (Bot positions, tray
    /// counter, booster bar) from SimState once per frame, and runs the booster
    /// bar, Hand mode and colour pick. Booster counts are spent only when the
    /// simulation's events confirm a use. Holds no game rules.
    /// </summary>
    public sealed class GameView
    {
        private const string SuperShooterLabel = "S";

        private readonly Camera camera;
        private readonly Transform botRoot;
        private readonly List<BotView> bots = new List<BotView>();
        private readonly List<float> removedFlashLeft = new List<float>();
        private readonly BoosterCounts boosterCounts = new BoosterCounts();
        private readonly BoosterModeState mode = new BoosterModeState();
        private readonly SuperShooterSweep sweep = new SuperShooterSweep();
        private readonly List<Coord> dueCubes = new List<Coord>();
        private readonly List<int> sweptElements = new List<int>();
        private readonly List<PipeStageChanged> sweptStages = new List<PipeStageChanged>();
        private readonly BotView superShooterBot;
        private DevBoosterCounts initialCounts = new DevBoosterCounts();
        private Palette palette;
        private ConveyorPath path;
        private float botSize;
        private int boardWidth;
        private SimState state;
        private BoosterMode shownMode;

        /// <summary>The Board's cubes and flashes.</summary>
        public BoardRenderer Board { get; }

        /// <summary>The Conveyor band and gate.</summary>
        public ConveyorView Conveyor { get; }

        /// <summary>The Slot frames.</summary>
        public SlotsView Slots { get; }

        /// <summary>The Queue.</summary>
        public QueueView Queue { get; }

        /// <summary>Level label, tray counter and phase label.</summary>
        public HudView Hud { get; }

        /// <summary>The win and loss overlay.</summary>
        public OverlayView Overlay { get; }

        /// <summary>The booster bar under the Queue.</summary>
        public BoosterBarView BoosterBar { get; }

        /// <summary>The "HAND" banner with the grown Queue panel.</summary>
        public ModeBannerView HandBanner { get; }

        /// <summary>The "Pick a color" banner.</summary>
        public ModeBannerView PickBanner { get; }

        /// <summary>The booster mode the player is in.</summary>
        public BoosterMode Mode => mode.Mode;

        /// <summary>Multiplier for the camera's orthographic size: a slight pull-back during the colour pick.</summary>
        public float CameraZoom => mode.Mode == BoosterMode.ColorPick ? Layout.ColorPickZoom : 1f;

        /// <summary>Creates every sub-view under <paramref name="parent"/>; nothing shows until <see cref="Build"/>.</summary>
        public GameView(Transform parent, Camera camera)
        {
            this.camera = camera != null ? camera : throw new ArgumentNullException(nameof(camera));
            Conveyor = new ConveyorView(parent);
            Board = new BoardRenderer(parent);
            Slots = new SlotsView(parent);
            Queue = new QueueView(parent);
            botRoot = new GameObject("Bots").transform;
            botRoot.SetParent(parent, false);
            superShooterBot = new BotView(botRoot, "SuperShooterBot");
            Hud = new HudView(parent, Conveyor.TrayCounterAnchor);
            BoosterBar = new BoosterBarView(parent);
            HandBanner = new ModeBannerView(parent, "HandBanner", ModeBannerView.HandTitle, Layout.HandBannerY, true);
            PickBanner = new ModeBannerView(parent, "PickBanner", ModeBannerView.PickTitle, Layout.PickBannerY, false);
            Overlay = new OverlayView(parent);
        }

        /// <summary>
        /// Sizes the pools for <paramref name="level"/>: one Cube per non-empty cell,
        /// one Queue Bot per Queue cell, and one launched Bot per Queue cell (the most
        /// Shooters a level can ever have). <paramref name="counts"/> are the
        /// booster counts every start and restart begins with (D34). Call once per
        /// level, then <see cref="Rebuild"/>.
        /// </summary>
        public void Build(LevelData level, DevBoosterCounts counts)
        {
            palette = level.Palette;
            initialCounts = counts ?? throw new ArgumentNullException(nameof(counts));
            boardWidth = level.Board.Width;
            botSize = Layout.CellSize(level.Board.Width, level.Board.Height) * Layout.BotCells;
            Board.Build(level);
            Queue.Build(level);
            Hud.SetLevel(level);
            EnsureBots(level.Queue.Cells.Count);
        }

        /// <summary>
        /// Shows <paramref name="newState"/> from scratch: all Cubes it has, no
        /// launched Bots, its Queue, no warning, no Finale label, no overlay, no
        /// booster mode, booster counts back to their starting values. Used at
        /// start and on restart; reuses every pooled object.
        /// </summary>
        public void Rebuild(SimState newState)
        {
            state = newState ?? throw new ArgumentNullException(nameof(newState));
            path = ConveyorPath.ForLevel(state.Lap);
            Board.ResetFrom(state.BoardView);
            for (var i = 0; i < bots.Count; i++)
            {
                bots[i].Hide();
                removedFlashLeft[i] = 0f;
            }

            boosterCounts.Reset(initialCounts);
            mode.Reset();
            sweep.Clear();
            sweptElements.Clear();
            sweptStages.Clear();
            superShooterBot.Hide();
            Queue.Reset(state.Queue);
            Slots.Build(state.SlotCount);
            Slots.SetWarning(state.SlotsFullWarningActive);
            Hud.SetFinale(state.Phase == SimPhase.Finale);
            Hud.RefreshTrays(state);
            Overlay.Hide();
            shownMode = BoosterMode.None;
            HandBanner.Show(false);
            PickBanner.Show(false);
            BoosterBar.SetVisible(true);
            RefreshBoosterBar();
        }

        /// <summary>Call first thing every frame: ends last frame's one-frame flashes.</summary>
        public void BeginFrame() => Board.ReleaseFlashes();

        /// <summary>Routes one event to the sub-view that shows it, and to the booster counts and mode.</summary>
        public void Handle(SimEvent simEvent)
        {
            boosterCounts.Handle(simEvent);
            var isRefusedPick = mode.Handle(simEvent);

            switch (simEvent)
            {
                case CubeDestroyed destroyed:
                    if (destroyed.ShooterId < 0)
                    {
                        // Super Shooter: already gone in the simulation, hidden by the sweep.
                        sweep.Add(destroyed.Cell);
                    }
                    else
                    {
                        Board.DestroyCube(destroyed.Cell);
                    }

                    break;
                case SurpriseRevealed revealed:
                    // Always before a CubeDestroyed of a hidden Cube, so no grey Cube is removed on screen (D39).
                    Board.RevealSurprise(revealed.Cell, revealed.Color);
                    break;
                case CubeRefilled refilled:
                    // The simulation has already put the Cube back; the view flies it in (D38).
                    Board.RefillCube(refilled.Cell, refilled.Color, refilled.PipeElementId, refilled.TotalLeft);
                    break;
                case PipeStageChanged stageChanged:
                    // A Pipe that Super Shooter drains changes when the sweep ends, like a removed one (D40, D47).
                    if (sweep.IsActive)
                    {
                        sweptStages.Add(stageChanged);
                    }
                    else
                    {
                        Board.SetPipeStage(stageChanged.ElementId, stageChanged.NewColor, stageChanged.TotalLeft);
                    }

                    break;
                case ElementHit hit:
                    Board.HitElement(hit.ElementId, hit.Cell, hit.HitsLeft);
                    break;
                case DoorRetracted retracted:
                    Board.RetractDoor(retracted.ElementId, retracted.NewLength);
                    break;
                case SnakeRetracted snakeRetracted:
                    Board.RetractSnake(snakeRetracted.ElementId, snakeRetracted.NewLength);
                    break;
                case IceCountChanged iceCount:
                    Board.SetIceCount(iceCount.ElementId, iceCount.CountLeft);
                    break;
                case IceBroken iceBroken:
                    // The simulation has opened the Cells; the Cubes under the Ice show as they are now (D42).
                    Board.BreakIce(iceBroken.ElementId, state.BoardView);
                    break;
                case ElementRemoved removedElement:
                    // A last hit or refill has already hidden its element; the Pipe that
                    // Super Shooter drains hides when the sweep ends (D40). Hiding twice is harmless.
                    if (sweep.IsActive)
                    {
                        sweptElements.Add(removedElement.ElementId);
                    }

                    break;
                case ShooterLaunched _:
                case QueueChanged _:
                case ShooterRevealed _:
                    Queue.Refresh(state.Queue);
                    break;
                case ShooterAmmoChanged changed:
                    // Launched Bots read their Ammo every frame; a Queue entry shows its new number, or keeps "?" (D40).
                    // Shooters inside a Tube (TubeIndex above 0) are not shown, so nothing changes on screen for them.
                    if (changed.EntryId >= 0 && changed.TubeIndex == 0)
                    {
                        Queue.Refresh(state.Queue);
                    }

                    break;
                case TubeAdvanced advanced:
                    // The next Shooter came out in the same cell (D41); the count reads from QueueState.
                    Queue.BeginTubeSlide(advanced.EntryId, advanced.RemainingInside);
                    Queue.Refresh(state.Queue);
                    break;
                case Shuffled shuffled:
                    Queue.BeginShuffle(shuffled.Moves);
                    Queue.Refresh(state.Queue);
                    break;
                case SuperShooterUsed _:
                    sweep.Begin(boardWidth, Layout.SuperSweepSeconds);
                    superShooterBot.ShowMarker(
                        Layout.SuperShooterBotPosition, Layout.SuperShooterBotColor, SuperShooterLabel, Layout.QueueBotSize);
                    break;
                case ShooterRemoved removed:
                    if (removed.EntryId >= 0)
                    {
                        Queue.FlashRemoved(removed.EntryId);
                    }
                    else if (removed.ShooterId >= 0 && removed.ShooterId < removedFlashLeft.Count)
                    {
                        removedFlashLeft[removed.ShooterId] = Layout.RemovedFlashSeconds;
                    }

                    break;
                case InputRejected rejected:
                    if (isRefusedPick && rejected.Input.Kind == InputKind.UseHand)
                    {
                        Queue.Shake(rejected.Input.Arg, rejected.Input.Arg2);
                    }

                    break;
                case KeyReleased _:
                    // The Key leaves its pocket; KeyWaiting or KeyFlying in the same tick says where it goes.
                    break;
                case KeyWaiting waiting:
                    Board.Key(waiting.KeyElementId)?.BeginWaiting();
                    break;
                case KeyFlying flying:
                    Board.Key(flying.KeyElementId)?.BeginFlight(flying.Column, flying.Tick, flying.ArrivalTick);
                    break;
                case LockOpened opened:
                    Board.Key(opened.KeyElementId)?.Hide();
                    Queue.FlashOpened(opened.EntryId);
                    Queue.Refresh(state.Queue);
                    break;
                case KeyDiscarded discarded:
                    Board.Key(discarded.KeyElementId)?.BeginFade();
                    break;
                case SlotsFullWarning warning:
                    Slots.SetWarning(warning.Active);
                    break;
                case FinaleEntered _:
                    Hud.SetFinale(true);
                    break;
                case Won _:
                    mode.Reset();
                    Overlay.ShowWon(camera);
                    break;
                case Lost lost:
                    mode.Reset();
                    Overlay.ShowLost(camera, lost.Reason);
                    break;
            }

            ApplyMode();
        }

        /// <summary>
        /// Advances the view-only animations by <paramref name="deltaSeconds"/>:
        /// the Super Shooter sweep, removal flashes, Door and refill animations,
        /// Shuffle lerps, the refusal shake and the Hand-mode pulse. Never touches the simulation.
        /// </summary>
        public void Animate(float deltaSeconds)
        {
            dueCubes.Clear();
            sweep.Advance(deltaSeconds, dueCubes);
            for (var i = 0; i < dueCubes.Count; i++)
            {
                Board.DestroyCube(dueCubes[i]);
            }

            if (!sweep.IsActive)
            {
                superShooterBot.Hide();
                for (var i = 0; i < sweptElements.Count; i++)
                {
                    Board.HideElement(sweptElements[i]);
                }

                sweptElements.Clear();
                for (var i = 0; i < sweptStages.Count; i++)
                {
                    Board.SetPipeStage(sweptStages[i].ElementId, sweptStages[i].NewColor, sweptStages[i].TotalLeft);
                }

                sweptStages.Clear();
            }

            for (var i = 0; i < removedFlashLeft.Count; i++)
            {
                if (removedFlashLeft[i] > 0f)
                {
                    removedFlashLeft[i] -= deltaSeconds;
                }
            }

            Board.AnimateKeys(deltaSeconds);
            Board.AnimateDoors(deltaSeconds);
            Board.AnimateSnakes(deltaSeconds);
            Board.AnimateIce(deltaSeconds);
            Board.AnimateRefills(deltaSeconds);
            Board.AnimateShake(deltaSeconds);
            Queue.Animate(deltaSeconds);
        }

        /// <summary>
        /// Places every launched Bot where the simulation has it, interpolated by
        /// <paramref name="alpha"/> of a tick, and updates the tray counter and
        /// the booster bar.
        /// </summary>
        public void RefreshContinuous(float alpha)
        {
            var shooters = state.Shooters;
            EnsureBots(shooters.Count);
            var lapOffset = alpha * state.Speed;
            var wrapLap = state.Phase == SimPhase.Finale;
            for (var i = 0; i < shooters.Count; i++)
            {
                if (removedFlashLeft[i] > 0f)
                {
                    bots[i].ShowFlash(Layout.RemovedFlashColor);
                    continue;
                }

                bots[i].Apply(shooters[i], palette, path, Slots, lapOffset, wrapLap, botSize);
            }

            // Flights follow simulation time: the last completed tick plus alpha, so a Key lands on its ArrivalTick.
            var now = state.Tick - 1 + alpha;
            var elementCount = state.BoardView.Elements.Count;
            for (var i = 0; i < elementCount; i++)
            {
                var key = Board.Key(i);
                if (key != null && key.TargetColumn >= 0)
                {
                    key.RefreshFlight(now, Queue.FrontCellCenter(key.TargetColumn));
                }
            }

            Hud.RefreshTrays(state);
            RefreshBoosterBar();
        }

        /// <summary>
        /// A press on the booster button of <paramref name="kind"/>. Add Tray and
        /// Shuffle reserve one use and return the input to send; Hand and Super
        /// Shooter enter their mode and send nothing yet. False when the booster
        /// cannot be used now (none left, a mode active, level over).
        /// </summary>
        public bool TryPressBooster(BoosterKind kind, out SimInput input)
        {
            input = default;
            if (!CanPress(kind))
            {
                return false;
            }

            switch (kind)
            {
                case BoosterKind.Hand:
                    mode.TryEnter(BoosterMode.Hand);
                    ApplyMode();
                    return false;
                case BoosterKind.SuperShooter:
                    mode.TryEnter(BoosterMode.ColorPick);
                    ApplyMode();
                    return false;
                default:
                    if (!boosterCounts.TryReserve(kind))
                    {
                        return false;
                    }

                    input = kind == BoosterKind.AddTray ? SimInput.UseAddTray() : SimInput.UseShuffle();
                    return true;
            }
        }

        /// <summary>A Hand-mode tap on the entry at (column, row): reserves Hand and returns its input.</summary>
        public bool TryPickEntry(int column, int row, out SimInput input)
        {
            input = default;
            if (mode.Mode != BoosterMode.Hand || boosterCounts.Available(BoosterKind.Hand) <= 0 || !mode.TryBeginPick())
            {
                return false;
            }

            boosterCounts.TryReserve(BoosterKind.Hand);
            input = SimInput.UseHand(column, row);
            return true;
        }

        /// <summary>
        /// A colour-pick tap on board cell (x, y): when it holds a Cube or a Board
        /// Element, reserves Super Shooter and returns its input for that Color.
        /// A hidden Surprise Cube shakes and is refused (D39). The simulation
        /// rejects a Color with no Cube left (D40), which releases the reservation.
        /// </summary>
        public bool TryPickCell(int x, int y, out SimInput input)
        {
            input = default;
            if (mode.Mode != BoosterMode.ColorPick || x < 0 || y < 0 || x >= state.BoardView.Width || y >= state.BoardView.Height)
            {
                return false;
            }

            var occupant = state.BoardView.Occupant(x, y);
            ColorId? color = null;
            if (occupant.Kind == OccupantKind.Cube && state.BoardView.IsHidden(x, y))
            {
                // D39: a hidden Colour cannot be picked; shake, spend nothing, stay in colour-pick mode.
                Board.ShakeCube(new Coord(x, y));
                return false;
            }

            if (occupant.Kind == OccupantKind.Cube)
            {
                color = occupant.Color;
            }
            else if (occupant.Kind == OccupantKind.Element)
            {
                // Null for a Key or a Wall: it has no Color to pick.
                color = state.BoardView.Elements[occupant.ElementId].Color;
            }

            if (!color.HasValue || boosterCounts.Available(BoosterKind.SuperShooter) <= 0 || !mode.TryBeginPick())
            {
                return false;
            }

            boosterCounts.TryReserve(BoosterKind.SuperShooter);
            input = SimInput.UseSuperShooter(color.Value);
            return true;
        }

        /// <summary>The banner's close button: leaves the mode and spends nothing.</summary>
        public void CloseMode()
        {
            mode.TryClose();
            ApplyMode();
        }

        private bool IsLevelOver => state == null || state.Phase == SimPhase.Won || state.Phase == SimPhase.Lost;

        private bool CanPress(BoosterKind kind) =>
            mode.Mode == BoosterMode.None && !IsLevelOver && boosterCounts.Available(kind) > 0;

        private void ApplyMode()
        {
            var current = mode.Mode;
            if (current == shownMode)
            {
                return;
            }

            shownMode = current;
            Queue.SetHandMode(current == BoosterMode.Hand);
            HandBanner.Show(current == BoosterMode.Hand);
            PickBanner.Show(current == BoosterMode.ColorPick);
            BoosterBar.SetVisible(current != BoosterMode.ColorPick);
        }

        private void RefreshBoosterBar()
        {
            for (var i = 0; i < BoosterKinds.Count; i++)
            {
                var kind = (BoosterKind)i;
                BoosterBar.SetButton(kind, boosterCounts.Available(kind), CanPress(kind));
            }
        }

        private void EnsureBots(int count)
        {
            while (bots.Count < count)
            {
                bots.Add(new BotView(botRoot, "Bot" + bots.Count));
                removedFlashLeft.Add(0f);
            }
        }
    }
}
