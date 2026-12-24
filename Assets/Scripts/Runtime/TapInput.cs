using UnityEngine;
using UnityEngine.InputSystem;

namespace LoopBlast.Runtime
{
    /// <summary>What a tap this frame asked for.</summary>
    public enum TapKind
    {
        /// <summary>No tap, or a tap on nothing tappable.</summary>
        None,

        /// <summary>
        /// The result overlay's main button: restart the level when the Game scene runs on its own; Continue after
        /// a win or Retry after a loss when the Menu scene hosts the level (Module 31).
        /// </summary>
        Restart,

        /// <summary>A Slot frame; Index is the Slot.</summary>
        Slot,

        /// <summary>A Queue column's front cell; Index is the column.</summary>
        Column,

        /// <summary>A booster button; Index is the <see cref="BoosterKind"/>.</summary>
        Booster,

        /// <summary>A Queue entry in Hand mode; Index is the column, Row the row.</summary>
        HandEntry,

        /// <summary>A board cell in colour-pick mode; Index is x, Row is y.</summary>
        BoardCell,

        /// <summary>The close button of the active mode banner.</summary>
        CloseMode,

        /// <summary>The Dev panel's "Levels" item: leave the level for the level list.</summary>
        Levels,

        /// <summary>The HUD pause button: open the pause panel (Module 32; it replaced the mute button).</summary>
        Pause,

        /// <summary>The Dev panel's "Auto" item: toggle autoplay (Module 24).</summary>
        Auto,

        /// <summary>The "Dev" button, or a press outside its open panel: open or close the panel (Module 27).</summary>
        DevMenu,

        /// <summary>The loss result's second button: back to the map (Module 31).</summary>
        ResultSecondary,

        /// <summary>The Dev panel's "Map" item: leave the level list for the map (Module 31).</summary>
        Map,

        /// <summary>A cell of the temporary Slot row (Module 33); Index is the cell.</summary>
        TemporarySlot
    }

    /// <summary>The result of one <see cref="TapInput.Poll"/>.</summary>
    public readonly struct Tap
    {
        /// <summary>What was tapped.</summary>
        public TapKind Kind { get; }

        /// <summary>Slot index, Queue column, booster or board x; 0 when unused.</summary>
        public int Index { get; }

        /// <summary>Queue row (HandEntry) or board y (BoardCell); 0 otherwise.</summary>
        public int Row { get; }

        /// <summary>Creates a tap result.</summary>
        public Tap(TapKind kind, int index, int row = 0)
        {
            Kind = kind;
            Index = index;
            Row = row;
        }

        /// <summary>No tap this frame.</summary>
        public static Tap None => new Tap(TapKind.None, 0);
    }

    /// <summary>
    /// Turns this frame's pointer input (mouse or touch, through the Input
    /// System) into at most one <see cref="Tap"/>, routed by the booster mode:
    /// - first, in every mode and over the overlay: the development menu when
    ///   it shows (its button, its panel's items, and while the panel is open
    ///   any other press, which only closes it), then the pause button, so their
    ///   presses never reach the game;
    /// - overlay up: only its button;
    /// - colour pick: the close button, then board cells;
    /// - Hand: Queue entries at any visible row first, then the close button; a
    ///   press counts on release and only if it did not drag, since a vertical
    ///   drag or the mouse wheel scrolls the Queue (<see cref="ScrollDelta"/>);
    /// - otherwise: booster bar, Slots, the temporary Slot row (Module 33), Queue front cells.
    /// No gameplay logic: whether the tap does anything is the simulation's call.
    /// </summary>
    public sealed class TapInput
    {
        private readonly Camera camera;
        private readonly OverlayView overlay;
        private readonly SlotsView slots;
        private readonly QueueView queue;
        private readonly BoosterBarView boosterBar;
        private readonly ModeBannerView handBanner;
        private readonly ModeBannerView pickBanner;
        private readonly BoardRenderer board;
        private readonly PauseButtonView pauseButton;
        private readonly DevMenuView devMenu;
        private bool isHandPress;
        private bool isDragging;
        private Vector2 pressWorld;
        private Vector2 lastWorld;

        /// <summary>World units the Hand-mode Queue should scroll this frame (positive moves rows up).</summary>
        public float ScrollDelta { get; private set; }

        /// <summary>Whether a press began this frame, wherever it landed (D87: any press can close a tutorial step).</summary>
        public bool IsNewPress { get; private set; }

        /// <summary>
        /// Creates the input reader for the given camera and tappable views. Every
        /// view hit-tests against its own current layout, so taps follow a screen
        /// change (Module 27). <paramref name="devMenu"/> is null in a release build.
        /// </summary>
        public TapInput(
            Camera camera,
            OverlayView overlay,
            SlotsView slots,
            QueueView queue,
            BoosterBarView boosterBar,
            ModeBannerView handBanner,
            ModeBannerView pickBanner,
            BoardRenderer board,
            PauseButtonView pauseButton,
            DevMenuView devMenu = null)
        {
            this.devMenu = devMenu;
            this.pauseButton = pauseButton;
            this.camera = camera;
            this.overlay = overlay;
            this.slots = slots;
            this.queue = queue;
            this.boosterBar = boosterBar;
            this.handBanner = handBanner;
            this.pickBanner = pickBanner;
            this.board = board;
        }

        /// <summary>The tap made this frame under <paramref name="mode"/>, or <see cref="Tap.None"/>.</summary>
        public Tap Poll(BoosterMode mode)
        {
            ScrollDelta = 0f;
            IsNewPress = false;
            var pointer = Pointer.current;
            if (pointer == null)
            {
                return Tap.None;
            }

            IsNewPress = pointer.press.wasPressedThisFrame;

            var world = ToWorld(pointer.position.ReadValue());
            if (devMenu != null && pointer.press.wasPressedThisFrame)
            {
                var devHit = devMenu.HitTest(world);
                if (devHit != DevMenuHit.None)
                {
                    isHandPress = false;
                    return new Tap(DevTapKind(devHit), 0);
                }
            }

            if (pauseButton != null && pointer.press.wasPressedThisFrame && pauseButton.HitTest(world))
            {
                isHandPress = false;
                return new Tap(TapKind.Pause, 0);
            }

            if (overlay.IsVisible)
            {
                isHandPress = false;
                if (!pointer.press.wasPressedThisFrame)
                {
                    return Tap.None;
                }

                switch (overlay.HitButton(world))
                {
                    case OverlayButton.Primary:
                        return new Tap(TapKind.Restart, 0);
                    case OverlayButton.Secondary:
                        return new Tap(TapKind.ResultSecondary, 0);
                    default:
                        return Tap.None;
                }
            }

            if (mode == BoosterMode.Hand)
            {
                ScrollByWheel();
                return PollHand(world, pointer.press.wasPressedThisFrame, pointer.press.isPressed);
            }

            isHandPress = false;
            if (!pointer.press.wasPressedThisFrame)
            {
                return Tap.None;
            }

            if (mode == BoosterMode.ColorPick)
            {
                if (pickBanner.HitClose(world))
                {
                    return new Tap(TapKind.CloseMode, 0);
                }

                var cell = board.HitTestCell(world);
                return cell.HasValue ? new Tap(TapKind.BoardCell, cell.Value.X, cell.Value.Y) : Tap.None;
            }

            var booster = boosterBar.HitTest(world);
            if (booster.HasValue)
            {
                return new Tap(TapKind.Booster, (int)booster.Value);
            }

            var slot = slots.HitTest(world);
            if (slot.HasValue)
            {
                return new Tap(TapKind.Slot, slot.Value);
            }

            // Module 33: the temporary Slot row, drawn over the bottom track (only while a continue keeps it open).
            var temporary = slots.HitTestTemporary(world);
            if (temporary.HasValue)
            {
                return new Tap(TapKind.TemporarySlot, temporary.Value);
            }

            var column = queue.HitTest(world);
            return column.HasValue ? new Tap(TapKind.Column, column.Value) : Tap.None;
        }

        /// <summary>
        /// Forgets the press in progress. A Hand-mode press counts on release, so one that closed a tutorial step (D87) or
        /// was held as a dialog opened (Module 53) must not pick a Queue entry when the finger lifts.
        /// </summary>
        public void CancelPress() => isHandPress = false;

        private void ScrollByWheel()
        {
            var mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            var wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0f)
            {
                // Wheel up shows the rows above: scroll content down.
                ScrollDelta -= Mathf.Sign(wheel) * Layout.HandScrollPerWheelNotch;
            }
        }

        /// <summary>
        /// One frame of the Hand-mode press: a drag scrolls, a release without a drag is the tap. Takes the pointer's
        /// state as plain values, so a test can hold and release it (Module 53).
        /// </summary>
        internal Tap PollHand(Vector2 world, bool wasPressed, bool isPressed)
        {
            if (wasPressed)
            {
                isHandPress = true;
                isDragging = false;
                pressWorld = world;
                lastWorld = world;
                return Tap.None;
            }

            if (!isHandPress)
            {
                return Tap.None;
            }

            if (isPressed)
            {
                if (!isDragging && Mathf.Abs(world.y - pressWorld.y) > Layout.HandDragThreshold)
                {
                    isDragging = true;
                }

                if (isDragging)
                {
                    ScrollDelta += world.y - lastWorld.y;
                }

                lastWorld = world;
                return Tap.None;
            }

            // Released this frame (or the press ended while not polled).
            isHandPress = false;
            if (isDragging)
            {
                return Tap.None;
            }

            var entry = queue.HitTestEntry(pressWorld);
            if (entry != null)
            {
                return new Tap(TapKind.HandEntry, entry.Column, entry.Row);
            }

            return handBanner.HitClose(pressWorld) ? new Tap(TapKind.CloseMode, 0) : Tap.None;
        }

        private static TapKind DevTapKind(DevMenuHit hit)
        {
            switch (hit)
            {
                case DevMenuHit.Levels:
                    return TapKind.Levels;
                case DevMenuHit.Auto:
                    return TapKind.Auto;
                case DevMenuHit.Map:
                    return TapKind.Map;
                default:
                    return TapKind.DevMenu;
            }
        }

        private Vector2 ToWorld(Vector2 screen) =>
            camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -camera.transform.position.z));
    }
}
