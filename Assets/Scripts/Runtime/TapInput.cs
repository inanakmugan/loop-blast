using UnityEngine;
using UnityEngine.InputSystem;

namespace LoopBlast.Runtime
{
    /// <summary>What a tap this frame asked for.</summary>
    public enum TapKind
    {
        /// <summary>No tap, or a tap on nothing tappable.</summary>
        None,

        /// <summary>The overlay button: restart the level.</summary>
        Restart,

        /// <summary>A Slot frame; Index is the Slot.</summary>
        Slot,

        /// <summary>A Queue column's front cell; Index is the column.</summary>
        Column
    }

    /// <summary>The result of one <see cref="TapInput.Poll"/>.</summary>
    public readonly struct Tap
    {
        /// <summary>What was tapped.</summary>
        public TapKind Kind { get; }

        /// <summary>Slot index or Queue column; 0 for None and Restart.</summary>
        public int Index { get; }

        /// <summary>Creates a tap result.</summary>
        public Tap(TapKind kind, int index)
        {
            Kind = kind;
            Index = index;
        }

        /// <summary>No tap this frame.</summary>
        public static Tap None => new Tap(TapKind.None, 0);
    }

    /// <summary>
    /// Turns this frame's pointer press (mouse or touch, through the Input System)
    /// into at most one <see cref="Tap"/>. Hit-test order: overlay button, Slots,
    /// Queue columns; while the overlay is up only its button is live. No
    /// gameplay logic: whether the tap does anything is the simulation's call.
    /// </summary>
    public sealed class TapInput
    {
        private readonly Camera camera;
        private readonly OverlayView overlay;
        private readonly SlotsView slots;
        private readonly QueueView queue;

        /// <summary>Creates the input reader for the given camera and tappable views.</summary>
        public TapInput(Camera camera, OverlayView overlay, SlotsView slots, QueueView queue)
        {
            this.camera = camera;
            this.overlay = overlay;
            this.slots = slots;
            this.queue = queue;
        }

        /// <summary>The tap pressed this frame, or <see cref="Tap.None"/>.</summary>
        public Tap Poll()
        {
            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame)
            {
                return Tap.None;
            }

            var screen = pointer.position.ReadValue();
            Vector2 world = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -camera.transform.position.z));

            if (overlay.IsVisible)
            {
                return overlay.HitButton(world) ? new Tap(TapKind.Restart, 0) : Tap.None;
            }

            var slot = slots.HitTest(world);
            if (slot.HasValue)
            {
                return new Tap(TapKind.Slot, slot.Value);
            }

            var column = queue.HitTest(world);
            return column.HasValue ? new Tap(TapKind.Column, column.Value) : Tap.None;
        }
    }
}
