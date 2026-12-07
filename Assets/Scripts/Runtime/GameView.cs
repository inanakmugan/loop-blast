using System;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Meta;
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
    /// Module 22: hits become projectiles from the firing Bot's front (spawned
    /// once the Bots are placed for the frame), Bots stretch on entry, drop into
    /// Slots, shrink when spent and kick on each hit, and Conveyor Bots light
    /// their antenna LEDs. Every effect tween carries this view's level id:
    /// <see cref="Rebuild"/> (restart) and <see cref="Dispose"/> (back to the
    /// level list) kill them all.
    /// Module 32: booster counts start from a <see cref="UI.BoosterStripPresenter"/>
    /// (the saved inventory, or the development counts), and a confirmed use is
    /// handed to it in the same call that spends it here. The HUD has a pause
    /// button instead of the mute button; <see cref="SetEffectsPaused"/> holds
    /// every tween of the level while a dialog is open.
    /// Module 33: a continue (ContinueApplied) brings the level back: the result
    /// reveal is dropped and the pause button returns. The temporary Slot row's
    /// events go to <see cref="SlotsView"/>, and its Bots wait at the row's cells.
    /// With <see cref="DefersResult"/> the revealed result is handed to the owner
    /// instead of the overlay.
    /// Module 49: a Super Shooter use plays the Super bot flight (<see cref="SuperBotView"/>). The use tick's removed
    /// Cubes become its shots; every other event of that tick is held and shown when the exit starts, and until then
    /// the Queue, the launched Bots and the tray counter show the state before the use. The view holds the
    /// simulation for the whole flight (<see cref="ISimHold"/>) and every level tap is ignored meanwhile.
    /// </summary>
    public sealed class GameView : ISimEventSink, ISimHold
    {
        private readonly Camera camera;
        private readonly SpriteRenderer background;
        private readonly Transform botRoot;
        private readonly EffectsConfig effectsConfig;
        private readonly UiConfig uiConfig;
        private readonly SoundPlayer sound;

        // The result buttons follow who runs the level (Module 31): the map (Continue, Retry and Map) or the scene alone.
        private bool isHosted;
        private readonly ShotEffects effects;
        private readonly List<ShotRequest> shots = new List<ShotRequest>();
        private readonly List<BotGlowView> glows = new List<BotGlowView>();
        private readonly ResultReveal resultReveal = new ResultReveal();
        private bool isRevealWon;
        private LossReason revealLossReason;
        private readonly List<BotView> bots = new List<BotView>();
        private readonly PendingTrays pendingTrays = new PendingTrays();
        private readonly ProgressTween zoomTween;
        private float zoomFrom = 1f;
        private float zoomTarget = 1f;
        private float zoom = 1f;
        private readonly List<LinkConnectorView> links = new List<LinkConnectorView>();
        private readonly BoosterCounts boosterCounts = new BoosterCounts();
        private readonly BoosterModeState mode = new BoosterModeState();

        // Module 49: the Super bot flight, and the use tick's events it holds back until its exit starts.
        private readonly SuperBotView superBot;
        private readonly List<SimEvent> heldEvents = new List<SimEvent>();
        private ColorId pickedColor;
        private UI.BoosterStripPresenter strip;
        private readonly SpriteLibrary sprites;

        // The level's palette as drawing colours, parsed once in Build (R7); shared by every view that tints.
        private Color[] paletteColors = new Color[0];
        private ConveyorVisualPath visualPath;

        // The last screen layout (Module 27): the exit stub reaches its Slot row.
        private ScreenLayout screenLayout = ScreenLayout.Reference;

        // Arc length of each launched Shooter on the visual path this frame, by Shooter id.
        private readonly List<float> arcs = new List<float>();
        private float botSize;
        private int boardWidth;
        private int boardHeight;
        private SimState state;
        private BoosterMode shownMode;

        /// <summary>The Board's Cubes and elements.</summary>
        public BoardRenderer Board { get; }

        /// <summary>The code-drawn track with its moving chevrons, the Board panel and the gate Trays.</summary>
        public ConveyorView Conveyor { get; }

        /// <summary>The Slot frames.</summary>
        public SlotsView Slots { get; }

        /// <summary>The Queue.</summary>
        public QueueView Queue { get; }

        /// <summary>Level label and tray counter.</summary>
        public HudView Hud { get; }

        /// <summary>The win and loss overlay.</summary>
        public OverlayView Overlay { get; }

        /// <summary>The booster bar under the Queue.</summary>
        public BoosterBarView BoosterBar { get; }

        /// <summary>The "HAND" banner with the grown Queue panel.</summary>
        public ModeBannerView HandBanner { get; }

        /// <summary>The "Pick a color" banner.</summary>
        public ModeBannerView PickBanner { get; }

        /// <summary>The pause button at the top left of the HUD (Module 32).</summary>
        public PauseButtonView PauseButton { get; }

        /// <summary>The booster mode the player is in.</summary>
        public BoosterMode Mode => mode.Mode;

        /// <summary>
        /// Multiplier for the camera's orthographic size: a slight pull-back during
        /// the colour pick and the Super bot flight, eased in and out over
        /// CameraPullSeconds (Module 22).
        /// </summary>
        public float CameraZoom => zoom;

        /// <summary>
        /// Creates every sub-view under <paramref name="parent"/>, with the shot
        /// effect pools sized by <paramref name="effectsConfig"/>; nothing shows until <see cref="Build"/>.
        /// Cues play through <paramref name="sound"/>, which outlives this view (Module 23). Every view draws
        /// with <paramref name="sprites"/>, which GameBootstrap owns (R1).
        /// </summary>
        public GameView(Transform parent, Camera camera, EffectsConfig effectsConfig, UiConfig uiConfig, SoundPlayer sound, SpriteLibrary sprites)
        {
            this.camera = camera != null ? camera : throw new ArgumentNullException(nameof(camera));
            this.effectsConfig = effectsConfig != null ? effectsConfig : throw new ArgumentNullException(nameof(effectsConfig));
            this.uiConfig = uiConfig != null ? uiConfig : throw new ArgumentNullException(nameof(uiConfig));
            this.sound = sound ?? throw new ArgumentNullException(nameof(sound));
            this.sprites = sprites ?? throw new ArgumentNullException(nameof(sprites));

            // One id object per level view: every tween of this level carries it.
            var levelId = new object();
            effects = new ShotEffects(parent, effectsConfig, levelId, OnShotLanded, OnTrayLanded, sprites);
            zoomTween = new ProgressTween(levelId, null, null);

            // A subtle vertical gradient behind everything, stretched over the whole screen by ApplyLayout.
            background = sprites.MakeSprite(parent, "Background", sprites.BackgroundGradient, Color.white, Layout.Sorting.BackgroundGradient);
            background.transform.localScale = SpriteLibrary.FitScale(background.sprite, Layout.BackgroundGradientWidth, Layout.BackgroundGradientHeight);
            Conveyor = new ConveyorView(parent, effectsConfig, levelId, sprites);
            Board = new BoardRenderer(parent, effects);
            Slots = new SlotsView(parent, effectsConfig, uiConfig, levelId, sprites);
            Queue = new QueueView(parent, effects);
            botRoot = new GameObject("Bots").transform;
            botRoot.SetParent(parent, false);
            superBot = new SuperBotView(botRoot, effects.Root, effectsConfig, levelId, sprites, Board, sound);
            Hud = new HudView(parent, Conveyor.TrayCounterAnchor, effectsConfig, levelId, sprites, uiConfig);
            BoosterBar = new BoosterBarView(parent, sprites, uiConfig);
            HandBanner = new ModeBannerView(parent, "HandBanner", ModeBannerView.HandTitle, true, sprites);
            PickBanner = new ModeBannerView(parent, "PickBanner", ModeBannerView.PickTitle, false, sprites);
            Overlay = new OverlayView(parent, sprites, uiConfig);
            PauseButton = new PauseButtonView(parent, sprites, uiConfig);
        }

        /// <summary>
        /// Places the views that follow the screen edges (Module 27): the title row ("Level N", mute) on the top
        /// safe edge, the Slot row under its gap, the booster bar, the Queue's cells, cut-off and Hand-mode area,
        /// both mode banners, the background over the whole visible rect and a showing overlay's dim; a running
        /// level's Bots take the exit stub down to the moved Slots. The board block does not move in world space;
        /// the camera does. Call after the camera took <paramref name="layout"/>'s framing; it never touches the
        /// simulation, so it is safe at any moment of a level.
        /// </summary>
        public void ApplyLayout(in ScreenLayout layout)
        {
            screenLayout = layout;
            if (state != null)
            {
                // Only the Bots' path: the loop is the same, so the chevrons keep theirs and do not jump.
                visualPath = BotPath(state, layout);
            }

            Hud.ApplyLayout(layout);
            PauseButton.ApplyLayout(layout);
            Slots.ApplyLayout(layout);
            BoosterBar.ApplyLayout(layout);
            Queue.ApplyLayout(layout);
            HandBanner.ApplyLayout(layout);
            PickBanner.ApplyLayout(layout);
            Overlay.Refit(camera);

            // The sprite's gradient spans the reference height inside BackgroundGradientHeight; scaled so it spans the
            // visible height instead, centred on it (exactly the 9:16 placement on a 9:16 screen).
            var visible = layout.VisibleRect;
            var height = Layout.BackgroundGradientHeight * visible.height / (2f * Layout.ReferenceHalfHeight);
            background.transform.localScale = SpriteLibrary.FitScale(background.sprite, Layout.BackgroundGradientWidth, height);
            background.transform.localPosition = new Vector2(visible.center.x, visible.center.y);
        }

        /// <summary>
        /// Sets who runs the level and its tier (Module 31): hosted by the map, the result shows Continue, or Retry
        /// and Map; on Hard and Very Hard levels the result dialog takes the tier colour from UiConfig (D65), and since
        /// Module 44 (D79) the title plate takes the tier's colour with "Level N" white; the pause button and the booster
        /// row stay as they are on every tier. Images and colours only; nothing is created.
        /// </summary>
        public void SetLevelContext(DifficultyTier tier, bool isHostedByMap)
        {
            isHosted = isHostedByMap;
            Hud.SetTier(tier);
            Overlay.SetTier(tier);
        }

        /// <summary>
        /// Sizes the pools for <paramref name="level"/>: one Cube per non-empty cell,
        /// one Queue Bot per Queue cell, and one launched Bot per Queue cell (the most
        /// Shooters a level can ever have). <paramref name="boosterStrip"/> gives the
        /// booster counts every start and restart begins with (the inventory, or
        /// D34's development counts) and takes each confirmed use. Call once per
        /// level, then <see cref="Rebuild"/>.
        /// </summary>
        public void Build(LevelData level, UI.BoosterStripPresenter boosterStrip)
        {
            paletteColors = PaletteColors.Parse(level.Palette);
            strip = boosterStrip ?? throw new ArgumentNullException(nameof(boosterStrip));
            boardWidth = level.Board.Width;
            boardHeight = level.Board.Height;
            superBot.Reserve(boardWidth * boardHeight);
            botSize = Layout.ConveyorBotSize(sprites.Art.BotBodyWidthFraction);
            Board.Build(level, paletteColors);
            Queue.Build(level, paletteColors);
            Hud.SetLevel(level);
            var shooterCells = ShooterCellCount(level.Queue);
            EnsureBots(shooterCells);

            // Module 33: no more Shooters than the level has can wait in the temporary Slot row at once.
            Slots.EnsureTemporaryCells(shooterCells);
        }

        // Queue cells that hold a Shooter: a Hammer never rides, so it needs no launched Bot (D56).
        private static int ShooterCellCount(QueueLayout queue)
        {
            var count = 0;
            foreach (var cell in queue.Cells)
            {
                count += cell.IsHammer ? 0 : 1;
            }

            return count;
        }

        /// <summary>
        /// Shows <paramref name="newState"/> from scratch: all Cubes it has, no
        /// launched Bots, its Queue, no warning, no overlay, no
        /// booster mode, booster counts back to their starting values. Used at
        /// start and on restart; reuses every pooled object.
        /// </summary>
        public void Rebuild(SimState newState)
        {
            state = newState ?? throw new ArgumentNullException(nameof(newState));

            // A Super bot flight cut short ends first, so the belt below snaps to the new run's speed (Module 49).
            superBot.Clear();
            heldEvents.Clear();
            visualPath = BotPath(state, screenLayout);
            Conveyor.SetPath(visualPath);
            Conveyor.SnapSpeed(BeltSpeed());

            // Every tween of the level dies here and every pooled effect goes back hidden; nothing is left on screen.
            effects.Clear();
            shots.Clear();
            Board.ResetFrom(state.BoardView);
            for (var i = 0; i < bots.Count; i++)
            {
                bots[i].ResetMotion();
                bots[i].Hide();
                glows[i].Hide();
                links[i].Hide();
            }

            pendingTrays.Clear();
            Conveyor.ResetEffects();
            Hud.ResetEffects();
            zoomTween.Stop();
            zoomFrom = 1f;
            zoomTarget = 1f;
            zoom = 1f;

            boosterCounts.Reset(strip);
            mode.Reset();
            Queue.Reset(state.Queue);
            Slots.Build(state.SlotCount);
            Slots.SetWarning(state.SlotsFullWarningActive);
            Hud.RefreshTrays(state, 0);
            resultReveal.Clear();
            IsResultDue = false;
            Overlay.Hide();
            shownMode = BoosterMode.None;
            HandBanner.Show(false);
            PickBanner.Show(false);
            BoosterBar.SetVisible(true);
            PauseButton.SetVisible(true);
            RefreshBoosterBar();
        }

        /// <summary>
        /// Holds (true) or releases every tween of this level (Module 32: an open dialog pauses the level). The
        /// view-time animations GameView runs itself are held by its owner not calling <see cref="Animate"/>.
        /// </summary>
        public void SetEffectsPaused(bool isPaused)
        {
            if (isPaused)
            {
                DG.Tweening.DOTween.Pause(effects.LevelId);
            }
            else
            {
                DG.Tweening.DOTween.Play(effects.LevelId);
            }
        }

        /// <summary>The booster strip state of <paramref name="kind"/> now (Available, Empty with "+", Locked).</summary>
        public UI.BoosterButtonState BoosterState(BoosterKind kind) =>
            strip.Button(BoosterKinds.IdOf(kind), boosterCounts.Available(kind)).State;

        /// <summary>Whether the green "+" of <paramref name="kind"/> may open Booster purchase now (no mode, level running).</summary>
        public bool CanOfferPurchase(BoosterKind kind) =>
            mode.Mode == BoosterMode.None && !IsLevelOver && !superBot.IsActive && BoosterState(kind) == UI.BoosterButtonState.Empty;

        /// <summary>A purchase during the level: <paramref name="kind"/> now has <paramref name="count"/> (the inventory's count).</summary>
        public void SetBoosterCount(BoosterKind kind, int count)
        {
            boosterCounts.SetCount(kind, count);
            RefreshBoosterBar();
        }

        /// <summary>
        /// Tears the level's effects down before its objects are destroyed (back
        /// to the level list, scene exit): kills every tween carrying this view's
        /// level id, so no tween outlives its target.
        /// </summary>
        public void Dispose()
        {
            effects.Clear();
            shots.Clear();
            superBot.Clear();
            heldEvents.Clear();
        }

        /// <summary>
        /// Routes one event to the sub-view that shows it, and to the booster
        /// counts and mode; plays the event's cue (<see cref="SoundCues.ForEvent"/>),
        /// whose picture starts in the same call.
        /// </summary>
        public void Handle(SimEvent simEvent)
        {
            boosterCounts.Handle(simEvent, out var spent);
            if (spent.HasValue)
            {
                // Taken from the inventory only now, after the simulation accepted the use (Module 32).
                strip.Spend(BoosterKinds.IdOf(spent.Value));
            }

            var isRefusedPick = mode.Handle(simEvent);
            if (simEvent is SuperShooterUsed used)
            {
                // Module 49: the Super bot flight starts collecting; the Queue keeps drawing the state before the use.
                pickedColor = used.Color;
                heldEvents.Clear();
                superBot.BeginCollect(paletteColors[used.Color.Value]);
                Queue.SetHeld(true);
                ApplyMode();
                return;
            }

            if (superBot.IsCollecting)
            {
                CollectForFlight(simEvent);
                return;
            }

            Show(simEvent, isRefusedPick, false);
        }

        // Module 49: an event of the use tick, after SuperShooterUsed. The Cubes the use removed are the flight's shots
        // (the Board forgets them now; they stay drawn until their shot lands); the use's own Surprise reveals flip at
        // once; every other event of the tick (the D40 Shooter changes, Queue, Slots, Pipes, Ice, Keys, warning,
        // Finale, Won or Lost) is held, in order, until the exit starts.
        private void CollectForFlight(SimEvent simEvent)
        {
            if (simEvent is CubeDestroyed destroyed && destroyed.ShooterId < 0)
            {
                Board.NoteCubeDestroyed(destroyed.Cell);
                superBot.AddCell(destroyed.Cell);
                return;
            }

            if (simEvent is SurpriseRevealed revealed && revealed.Color == pickedColor)
            {
                sound.Play(SoundCues.ForEvent(simEvent));
                Board.RevealSurprise(revealed.Cell, revealed.Color);
                return;
            }

            heldEvents.Add(simEvent);
        }

        // Shows one event: its cue and its picture. isReplay marks an event held back by the Super bot flight and
        // shown at its exit (Module 49).
        private void Show(SimEvent simEvent, bool isRefusedPick, bool isReplay)
        {
            sound.Play(SoundCues.ForEvent(simEvent));

            switch (simEvent)
            {
                case CubeDestroyed destroyed:
                    // R4: the Board's Cube-presence grid follows the events, never the BoardView.
                    Board.NoteCubeDestroyed(destroyed.Cell);
                    if (destroyed.ShooterId < 0)
                    {
                        // A Super Shooter Cube outside a flight (never expected): it pops at once.
                        Board.SweepCube(destroyed.Cell);
                    }
                    else
                    {
                        // The Cube stays drawn until the projectile, spawned in RefreshContinuous, lands (D52).
                        Board.BeginCubeHit(destroyed.Cell);
                        shots.Add(new ShotRequest(destroyed.ShooterId, destroyed.Cell, -1));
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
                    // A Pipe that Super Shooter drains changes when the flight's exit starts (D40, D47, Module 49).
                    Board.SetPipeStage(stageChanged.ElementId, stageChanged.NewColor, stageChanged.TotalLeft);
                    break;
                case ElementHit hit:
                    // The number changes now; the squash, the debris and a last hit's removal wait for the projectile.
                    Board.BeginElementHit(hit.ElementId);
                    Board.HitElement(hit.ElementId, hit.Cell, hit.HitsLeft);
                    shots.Add(new ShotRequest(hit.ShooterId, hit.Cell, hit.ElementId));
                    break;
                case ShooterEntered entered:
                    // From the Queue, a Slot or a Hand pick alike: the Bot stretches out and squashes onto its Tray.
                    if (entered.ShooterId >= 0 && entered.ShooterId < bots.Count)
                    {
                        bots[entered.ShooterId].BeginLaunch();
                    }

                    break;
                case ShooterParked parked:
                    if (parked.ShooterId >= 0 && parked.ShooterId < bots.Count)
                    {
                        bots[parked.ShooterId].BeginPark(effectsConfig.SlotDropDistance * Layout.SlotBotSize);
                    }

                    break;
                case ShooterVanished vanished:
                    VanishBot(vanished.ShooterId);
                    Slots.ClearTemporaryShooter(vanished.ShooterId);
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
                case HammerLaunched hammerLaunched:
                    // Before the column's QueueChanged, so the Hammer still has its cell (D56); it lands on its ArrivalTick.
                    var hammerStart = Queue.HammerStart(hammerLaunched.EntryId, out var hammerSize);
                    Board.BeginHammerFlight(hammerStart, hammerSize, hammerLaunched.Tick, hammerLaunched.ArrivalTick);
                    break;
                case PlankCountChanged plankCount:
                    Board.LandHammer(plankCount.ElementId, plankCount.CountLeft);
                    break;
                case PlankBroken plankBroken:
                    // The simulation has opened the Cells; the Cubes under the Plank show as they are now (D56).
                    Board.BreakPlank(plankBroken.ElementId, state.BoardView);
                    break;
                case ElementRemoved removedElement:
                    // A last hit or refill hides its element when its projectile or flight lands; the Pipe that Super
                    // Shooter drains hides when the flight's exit starts (D40, Module 49). Hiding twice is harmless.
                    if (isReplay && state.BoardView.Elements[removedElement.ElementId].Type == ElementType.Pipe)
                    {
                        Board.HideElement(removedElement.ElementId);
                    }

                    break;
                case QueueChanged changed:
                    // R4: the event names the rows that moved up; they slide before the column re-lays out.
                    Queue.Shift(state.Queue, changed.Column, changed.FirstMovedRow);
                    Queue.Refresh(state.Queue);
                    break;
                case ShooterLaunched launched:
                    if (launched.FromTemporarySlot.HasValue)
                    {
                        Slots.ClearTemporaryCell(launched.FromTemporarySlot.Value);
                    }

                    Queue.Refresh(state.Queue);
                    break;
                case ShooterRevealed _:
                    Queue.Refresh(state.Queue);
                    break;
                case ContinueApplied _:
                    // Module 33: the level runs again from the state it was lost in; the result reveal is dropped.
                    resultReveal.Clear();
                    IsResultDue = false;
                    Overlay.Hide();
                    PauseButton.SetVisible(true);
                    sound.RestoreMusic();
                    break;
                case ShooterMovedToTemporaryRow moved:
                    Slots.MoveToTemporaryRow(moved.ToIndex, moved.ShooterId);
                    if (moved.ShooterId >= 0 && moved.ShooterId < bots.Count)
                    {
                        bots[moved.ShooterId].BeginPark(effectsConfig.SlotDropDistance * Slots.TemporaryBotSize);
                    }

                    break;
                case TemporaryRowClosed _:
                    Slots.CloseTemporaryRow();
                    break;
                case ShooterAmmoChanged ammoChanged:
                    // Launched Bots read their Ammo every frame; a Queue entry shows its new number, or keeps "?" (D40).
                    // Shooters inside a Tube (TubeIndex above 0) are not shown, so nothing changes on screen for them.
                    if (ammoChanged.EntryId >= 0 && ammoChanged.TubeIndex == 0)
                    {
                        Queue.Refresh(state.Queue);
                    }

                    break;
                case TubeAdvanced advanced:
                    // The next Shooter came out in the same cell (D41); the count reads from QueueState. After a vanish
                    // at 0 Ammo the old Shooter flashes first (R4, Module 30).
                    if (advanced.VanishedColor.HasValue)
                    {
                        Queue.BeginTubeVanish(advanced.EntryId, advanced.VanishedColor.Value, advanced.RemainingInside);
                    }
                    else
                    {
                        Queue.BeginTubeSlide(advanced.EntryId, advanced.RemainingInside);
                    }

                    Queue.Refresh(state.Queue);
                    break;
                case Shuffled shuffled:
                    Queue.BeginShuffle(shuffled.Moves);
                    Queue.Refresh(state.Queue);
                    break;
                case TraysAdded _:
                    // The counter keeps the old count until a Tray lands on the Gate stack (view only, capped).
                    var token = pendingTrays.Add(effectsConfig.AddTrayCounterMaxDelaySeconds);
                    var button = BoosterBar.ButtonCenter(BoosterKind.AddTray);
                    if (!effects.FlyTray(button, Conveyor.TopGateTrayPosition, token))
                    {
                        // No flight to wait for: the Tray counts, and sounds, at once.
                        pendingTrays.Land(token);
                        sound.Play(SoundCue.TrayAdded);
                    }

                    break;
                case FinaleEntered _:
                    Conveyor.BeginFinaleWave();
                    break;
                case ShooterRemoved removed:
                    // Left at 0 by Super Shooter: it shrinks away with a puff, like a spent Bot (Module 22). A replayed
                    // Queue entry already began its vanish while the held Queue still showed it (ReleaseFlight).
                    if (removed.EntryId >= 0)
                    {
                        if (!isReplay)
                        {
                            Queue.VanishRemoved(removed.EntryId);
                        }
                    }
                    else
                    {
                        VanishBot(removed.ShooterId);
                        Slots.ClearTemporaryShooter(removed.ShooterId);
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
                    Queue.OpenLock(opened.EntryId);
                    Queue.Refresh(state.Queue);
                    break;
                case KeyDiscarded discarded:
                    Board.Key(discarded.KeyElementId)?.BeginFade();
                    break;
                case SlotsFullWarning warning:
                    Slots.SetWarning(warning.Active);
                    break;
                case Won _:
                    // The overlay waits for the last projectiles, pops and a running flight (view only, capped); see Animate.
                    mode.Reset();
                    PauseButton.SetVisible(false);
                    isRevealWon = true;
                    resultReveal.Begin(RevealCap());
                    break;
                case Lost lost:
                    mode.Reset();
                    PauseButton.SetVisible(false);
                    isRevealWon = false;
                    revealLossReason = lost.Reason;
                    resultReveal.Begin(RevealCap());
                    break;
            }

            ApplyMode();
        }

        /// <summary>
        /// Advances the view-only animations by <paramref name="deltaSeconds"/>:
        /// the belt scroll, the Super bot flight, Door and refill animations,
        /// Shuffle lerps, the refusal shake, the Hand-mode pulse, the camera
        /// pull-back, held-back Trays and the result reveal. Never touches the simulation.
        /// </summary>
        public void Animate(float deltaSeconds)
        {
            AnimateFlight(deltaSeconds);
            AnimateZoom();
            if (pendingTrays.Advance(deltaSeconds) > 0)
            {
                // A flight outlasted the cap: the counter shows its Tray now; the landing still squashes and punches.
                Hud.RefreshTrays(state, pendingTrays.Count);
            }

            Conveyor.Animate(BeltSpeed(), deltaSeconds);
            Board.AnimateKeys(deltaSeconds);
            Board.AnimateDoors(deltaSeconds);
            Board.AnimateSnakes(deltaSeconds);
            Board.AnimateFlips();
            if (Board.AnimateRefills(deltaSeconds) > 0)
            {
                sound.Play(SoundCue.Refill);
            }

            Board.AnimateShake(deltaSeconds);
            Queue.Animate(deltaSeconds);

            // Shots handled this frame fire in RefreshContinuous, so they count as in flight too.
            var isBusy = shots.Count > 0 || effects.ActiveProjectiles > 0 || effects.ActivePops > 0 || superBot.IsActive;
            if (resultReveal.Advance(deltaSeconds, isBusy))
            {
                if (DefersResult)
                {
                    // Module 33: the owner opens the win screen or the continue offer instead of the overlay.
                    IsResultDue = true;
                }
                else
                {
                    ShowResultOverlay();
                }

                // The jingle comes with the overlay, over ducked music, which returns at the next start or restart.
                sound.Play(isRevealWon ? SoundCue.Win : SoundCue.Loss);
                sound.DuckMusic();
            }
        }

        /// <summary>
        /// Module 33: when true, the result reveal sets <see cref="IsResultDue"/> instead of showing the overlay, and
        /// the owner (GameBootstrap) opens the win screen or the continue offer. Campaign levels, and level list runs
        /// without Auto, set it; a direct run keeps the overlay.
        /// </summary>
        public bool DefersResult { get; set; }

        /// <summary>The level's result is due and waits for its dialog (<see cref="DefersResult"/>); cleared by <see cref="TakeResultDue"/>.</summary>
        public bool IsResultDue { get; private set; }

        /// <summary>Whether the due result is a win (else a loss for <see cref="RevealLossReason"/>).</summary>
        public bool IsRevealWon => isRevealWon;

        /// <summary>The loss reason of a due loss.</summary>
        public LossReason RevealLossReason => revealLossReason;

        /// <summary>Takes the due result: true once per reveal.</summary>
        public bool TakeResultDue()
        {
            if (!IsResultDue)
            {
                return false;
            }

            IsResultDue = false;
            return true;
        }

        /// <summary>Shows the overlay for the revealed result (a direct run, or a development run's win and declined continue).</summary>
        public void ShowResultOverlay()
        {
            if (isRevealWon)
            {
                Overlay.ShowWon(camera, isHosted);
            }
            else
            {
                Overlay.ShowLost(camera, revealLossReason, isHosted);
            }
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
            if (IsFlightFrozen)
            {
                // Module 49: until the flight's exit the launched Bots, their links and the tray counter keep showing
                // the state before the use (no tick runs meanwhile); only running squashes and vanishes play on.
                for (var i = 0; i < bots.Count; i++)
                {
                    bots[i].RefreshMotion();
                }

                RefreshBoosterBar();
                return;
            }

            var lapOffset = alpha * state.Speed;
            var wrapLap = state.Phase == SimPhase.Finale;
            var gap = state.Config.TrayGapUnits * visualPath.WorldPerUnitOnEdges;
            for (var i = 0; i < shooters.Count; i++)
            {
                var shooter = shooters[i];
                if (shooter.Location == ShooterLocation.OnConveyor)
                {
                    // A linked follower rides rigidly behind the member ahead (view only); everyone else maps its lap position.
                    var isFollower = i > 0 && shooters[i - 1].GroupId == shooter.GroupId && shooters[i - 1].Location == ShooterLocation.OnConveyor;
                    arcs[i] = isFollower
                        ? RigidGroup.FollowerArc(visualPath, arcs[i - 1], gap, wrapLap)
                        : visualPath.ArcAt(shooter.Position + lapOffset, wrapLap);
                }

                if (bots[i].IsVanishing)
                {
                    // Spent: it shrinks where it was last drawn and hides itself at the end.
                    bots[i].RefreshMotion();
                    continue;
                }

                bots[i].Apply(shooter, paletteColors, visualPath, arcs[i], wrapLap, Slots, botSize);
                RefreshGlow(i, shooter);
            }

            RefreshLinks(shooters);
            FireShots();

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

            // Hammers land on the Plank on their ArrivalTick the same way (D56).
            Board.RefreshHammerFlights(now);

            Hud.RefreshTrays(state, pendingTrays.Count);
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

        /// <summary>
        /// Module 49: true while the simulation must not tick, from the Super Shooter use until its flight has ended
        /// (SimDriver checks it after every tick and before every frame).
        /// </summary>
        public bool IsHoldingSim => superBot.IsActive;

        /// <summary>
        /// Module 49: true from a colour pick waiting for its result until the Super bot flight has ended; every level
        /// tap (Queue, Slots, boosters, board, mode close, pause) does nothing then.
        /// </summary>
        public bool IsInputHeld => superBot.IsActive || (mode.Mode == BoosterMode.ColorPick && mode.IsAwaitingResult);

        /// <summary>True while a Super bot flight plays (Module 49 Play Mode test).</summary>
        public bool IsFlightPlaying => superBot.IsActive;

        /// <summary>Seconds since the current Super bot flight launched (Module 49 Play Mode test).</summary>
        public float FlightElapsed => superBot.Elapsed;

        private bool IsLevelOver => state == null || state.Phase == SimPhase.Won || state.Phase == SimPhase.Lost;

        // Until the flight's exit starts, the Queue, the launched Bots and the tray counter show the state before the use.
        private bool IsFlightFrozen => superBot.IsActive && !superBot.IsExitStarted;

        // The track's target speed in lap units per second: the simulation's lap speed while the level
        // runs (doubled in the Finale), 0 once it is won or lost or while the Super bot flight holds the ticks.
        private float BeltSpeed() => IsLevelOver || superBot.IsActive ? 0f : state.Speed * state.Config.TicksPerSecond;

        private bool CanPress(BoosterKind kind) =>
            mode.Mode == BoosterMode.None && !IsLevelOver && !superBot.IsActive && boosterCounts.Available(kind) > 0 &&
            strip.IsUnlocked(BoosterKinds.IdOf(kind));

        private void ApplyMode()
        {
            var current = mode.Mode;

            // The booster bar stays hidden from the colour pick until the Super bot flight has ended.
            BoosterBar.SetVisible(current != BoosterMode.ColorPick && !superBot.IsActive);
            if (current == shownMode)
            {
                return;
            }

            shownMode = current;
            Queue.SetHandMode(current == BoosterMode.Hand);
            HandBanner.Show(current == BoosterMode.Hand);
            PickBanner.Show(current == BoosterMode.ColorPick);
        }

        // Module 49: starts the flight once the use tick's events are all routed, advances it, and at its exit shows
        // the held events; at its end the belt and the booster bar come back.
        private void AnimateFlight(float deltaSeconds)
        {
            if (superBot.IsCollecting)
            {
                LaunchFlight();
            }

            superBot.Advance(deltaSeconds, out var hasExitStarted, out var hasEnded);
            if (hasExitStarted)
            {
                ReleaseFlight();
            }

            if (hasEnded)
            {
                Conveyor.SnapSpeed(BeltSpeed());
                ApplyMode();
            }
        }

        private void LaunchFlight()
        {
            var extent = Board.Extent;
            var launcher = Layout.SuperShooterBotPosition + effectsConfig.SuperBotLauncherOffset;

            // Above the visible top even with the camera pulled back, by a whole bot.
            var visible = screenLayout.VisibleRect;
            var exitY = visible.center.y + (visible.yMax - visible.center.y) * Layout.ColorPickZoom +
                        Layout.QueueBotSize * effectsConfig.SuperBotSizeScale;
            var frame = new UI.SuperBotFrame(
                extent.xMin, extent.yMax, Board.CellSize, new UI.SuperBotPoint(launcher.x, launcher.y), exitY);
            superBot.Launch(boardWidth, boardHeight, frame);
            Conveyor.SnapSpeed(0f);
        }

        // The exit starts: Queue entries the use left at 0 at the front vanish where the held Queue still shows them,
        // then the Queue, the Bots and the tray counter follow the state again and the held events play in order.
        private void ReleaseFlight()
        {
            for (var i = 0; i < heldEvents.Count; i++)
            {
                if (heldEvents[i] is ShooterRemoved removed && removed.EntryId >= 0)
                {
                    Queue.VanishRemoved(removed.EntryId);
                }
            }

            Queue.SetHeld(false);
            for (var i = 0; i < heldEvents.Count; i++)
            {
                Show(heldEvents[i], false, true);
            }

            heldEvents.Clear();
        }

        private void RefreshBoosterBar()
        {
            for (var i = 0; i < BoosterKinds.Count; i++)
            {
                var kind = (BoosterKind)i;
                var button = strip.Button(BoosterKinds.IdOf(kind), boosterCounts.Available(kind));
                var isEnabled = button.State == UI.BoosterButtonState.Empty ? CanOfferPurchase(kind) : CanPress(kind);
                BoosterBar.SetButton(kind, button, isEnabled);
            }
        }

        // A Conveyor Bot's antenna LEDs glow in its Colour and pulse with each hit, and its muzzle flashes; Queue
        // and Slot Bots show none.
        private void RefreshGlow(int index, ShooterInstance shooter)
        {
            if (shooter.Location != ShooterLocation.OnConveyor)
            {
                glows[index].Hide();
                return;
            }

            var bot = bots[index];
            glows[index].Show(
                effects.ToParentSpace(bot.AntennaLeft),
                effects.ToParentSpace(bot.AntennaRight),
                effects.ToParentSpace(bot.Front),
                paletteColors[shooter.Color.Value],
                botSize,
                bot.KickElapsed,
                effectsConfig);
        }

        // Spawns this frame's hits from where the firing Bots are drawn now: the Bot kicks back and a projectile
        // flies to the hit Cell. With the projectile pool exhausted the hit lands at once (no delay, no projectile).
        private void FireShots()
        {
            var cellSize = Board.CellSize;
            for (var i = 0; i < shots.Count; i++)
            {
                var shot = shots[i];
                var target = Board.CellToWorld(shot.Cell.X, shot.Cell.Y);
                var hasBot = shot.ShooterId >= 0 && shot.ShooterId < bots.Count && shot.ShooterId < state.Shooters.Count;
                var isFlying = false;
                if (hasBot)
                {
                    var bot = bots[shot.ShooterId];
                    bot.Kick(effectsConfig.BotRecoilDistance * cellSize);
                    sound.Play(SoundCue.Shot);
                    var color = paletteColors[state.Shooters[shot.ShooterId].Color.Value];
                    isFlying = effects.Fire(effects.ToParentSpace(bot.Front), target, color, cellSize, shot.Cell, shot.ElementId);
                }

                if (!isFlying)
                {
                    OnShotLanded(new ShotLanding(shot.Cell, shot.ElementId));
                }
            }

            shots.Clear();
        }

        // A spent or Super-Shooter-removed launched Bot shrinks where it is with a puff; GameView stops placing it
        // until it is gone (Module 22). Nothing for a Bot that is not drawn (still waiting to enter).
        private void VanishBot(int shooterId)
        {
            if (shooterId < 0 || shooterId >= bots.Count)
            {
                return;
            }

            var bot = bots[shooterId];
            if (bot.BeginVanish())
            {
                glows[shooterId].Hide();
                effects.Puff(bot.Position, bot.Size);
            }
        }

        // Eases the camera into its pull-back while the colour pick or the Super bot flight runs, and back out after.
        private void AnimateZoom()
        {
            var target = mode.Mode == BoosterMode.ColorPick || superBot.IsActive ? Layout.ColorPickZoom : 1f;
            if (!Mathf.Approximately(target, zoomTarget))
            {
                zoomFrom = zoom;
                zoomTarget = target;
                zoomTween.Start(effectsConfig.CameraPullSeconds);
            }

            zoom = zoomTween.IsRunning ? Mathf.Lerp(zoomFrom, zoomTarget, EffectCurves.EaseInOut(zoomTween.Value)) : zoomTarget;
        }

        // The result overlay waits at most this long: past a running Super bot flight when the level ends in one (Module 49).
        private float RevealCap() => superBot.Remaining + effectsConfig.WinRevealMaxDelaySeconds;

        private void OnTrayLanded(int token)
        {
            pendingTrays.Land(token);
            Conveyor.SquashTopTray();
            Hud.PunchTrays();
            sound.Play(SoundCue.TrayAdded);
            if (state != null)
            {
                Hud.RefreshTrays(state, pendingTrays.Count);
            }
        }

        private void OnShotLanded(ShotLanding landing)
        {
            if (landing.ElementId < 0)
            {
                Board.LandCubeHit(landing.Cell);
                sound.Play(SoundCue.CubePop);
            }
            else
            {
                // A Hard Pixel's removal pops like a Cube; every other element landing is a hit (Door and Snake last hits too).
                var isHardPixelRemoved = Board.LandElementHit(landing.ElementId, landing.Cell);
                sound.Play(isHardPixelRemoved ? SoundCue.CubePop : SoundCue.ElementHit);
            }
        }

        private void EnsureBots(int count)
        {
            while (bots.Count < count)
            {
                var bot = new BotView(botRoot, "Bot" + bots.Count, effectsConfig, effects.LevelId, sprites);
                bot.DrawAsOneUnit();
                glows.Add(new BotGlowView(effects.Root, "Bot" + bots.Count, sprites));
                bots.Add(bot);
                arcs.Add(0f);
                links.Add(new LinkConnectorView(botRoot, "LinkConnector" + links.Count, sprites, effectsConfig));
            }
        }

        // A connector between each pair of launched members of one group (consecutive Ids, launched together)
        // while both ride the Conveyor or both are parked; connector i joins Shooters i and i + 1.
        private void RefreshLinks(IReadOnlyList<ShooterInstance> shooters)
        {
            var bodyWidthFraction = sprites.Art.BotBodyWidthFraction;
            for (var i = 0; i < links.Count; i++)
            {
                if (i + 1 >= shooters.Count || !AreJoined(shooters[i], shooters[i + 1]) || bots[i].IsVanishing || bots[i + 1].IsVanishing)
                {
                    links[i].Hide();
                    continue;
                }

                var size = shooters[i].Location == ShooterLocation.OnConveyor ? botSize
                    : shooters[i].Location == ShooterLocation.InTemporaryRow || shooters[i + 1].Location == ShooterLocation.InTemporaryRow
                        ? Slots.TemporaryBotSize
                        : Layout.SlotBotSize;
                var bodyHalf = LinkConnectorView.BodyHalf(size, bodyWidthFraction);
                links[i].Show(bots[i].Position, bots[i + 1].Position, bodyHalf, 0f, false);
            }
        }

        // The rounded lap of the level with an exit stub down to the layout's Slot row. View only: lap positions,
        // firing and the sharp path come from the simulation's lap geometry, which no layout changes.
        private static ConveyorVisualPath BotPath(SimState forState, in ScreenLayout layout) =>
            new ConveyorVisualPath(ConveyorPath.ForLevel(forState.Lap), forState.Lap, Layout.TrackCenterlineRadius, layout.ExitStubLength);

        // Both riding, or both waiting: in the Slots, in the temporary Slot row, or split between them (D25).
        private static bool AreJoined(ShooterInstance a, ShooterInstance b) =>
            a.GroupId == b.GroupId &&
            ((a.Location == ShooterLocation.OnConveyor && b.Location == ShooterLocation.OnConveyor) || (IsWaiting(a) && IsWaiting(b)));

        private static bool IsWaiting(ShooterInstance shooter) =>
            shooter.Location == ShooterLocation.Parked || shooter.Location == ShooterLocation.InTemporaryRow;

        // A hit waiting for this frame's Bot positions: the firing Shooter, the hit Cell and the element (-1 for a Cube).
        private readonly struct ShotRequest
        {
            public ShotRequest(int shooterId, Coord cell, int elementId)
            {
                ShooterId = shooterId;
                Cell = cell;
                ElementId = elementId;
            }

            public int ShooterId { get; }

            public Coord Cell { get; }

            public int ElementId { get; }
        }
    }
}
