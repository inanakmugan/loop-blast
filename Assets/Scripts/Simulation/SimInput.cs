using System;
using LoopBlast.Core;

namespace LoopBlast.Simulation
{
    /// <summary>What a player tap asks for.</summary>
    public enum InputKind
    {
        /// <summary>Launch the front Shooter (or its linked group) of Queue column Arg.</summary>
        LaunchFromQueue,

        /// <summary>Relaunch the Shooter (or its linked group) parked in Slot Arg.</summary>
        LaunchFromSlot,

        /// <summary>Add Tray booster: Tray total +1 for this level.</summary>
        UseAddTray,

        /// <summary>Hand booster: launch the Queue entry at column Arg, row Arg2, as if it were at the front (D29).</summary>
        UseHand,

        /// <summary>Shuffle booster: permute every unlinked Queue entry (D17).</summary>
        UseShuffle,

        /// <summary>Super Shooter booster: remove every Cube and Shooter of Color Arg (D16).</summary>
        UseSuperShooter,

        /// <summary>Relaunch the Shooter (or its linked group) in cell Arg of the temporary Slot row (D25).</summary>
        LaunchFromTemporarySlot,

        /// <summary>
        /// The continue after a loss (D25): accepted only while the phase is Lost.
        /// Its price belongs to Meta; the simulation applies it unconditionally.
        /// </summary>
        Continue
    }

    /// <summary>
    /// One player tap, applied at the tick it is passed to <see cref="Sim.Step"/>.
    /// The arguments are not range-checked here: out-of-range taps are valid
    /// input that the simulation rejects with a reason.
    /// </summary>
    public readonly struct SimInput : IEquatable<SimInput>
    {
        /// <summary>What the tap asks for.</summary>
        public InputKind Kind { get; }

        /// <summary>Queue column, Slot index or Color value, depending on <see cref="Kind"/>; 0 when unused.</summary>
        public int Arg { get; }

        /// <summary>Queue row for <see cref="InputKind.UseHand"/>; 0 for every other kind.</summary>
        public int Arg2 { get; }

        /// <summary>Creates an input; throws for an undefined kind (a programming error, not a player error).</summary>
        public SimInput(InputKind kind, int arg, int arg2 = 0)
        {
            if (!Enum.IsDefined(typeof(InputKind), kind))
            {
                throw new ArgumentOutOfRangeException(nameof(kind), kind, $"{nameof(InputKind)} must be a defined value.");
            }

            Kind = kind;
            Arg = arg;
            Arg2 = arg2;
        }

        /// <summary>A tap on the front Shooter of a Queue column.</summary>
        public static SimInput LaunchFromQueue(int column) => new SimInput(InputKind.LaunchFromQueue, column);

        /// <summary>A tap on a parked Shooter.</summary>
        public static SimInput LaunchFromSlot(int slotIndex) => new SimInput(InputKind.LaunchFromSlot, slotIndex);

        /// <summary>The Add Tray button.</summary>
        public static SimInput UseAddTray() => new SimInput(InputKind.UseAddTray, 0);

        /// <summary>A Hand pick of the entry at (column, row).</summary>
        public static SimInput UseHand(int column, int row) => new SimInput(InputKind.UseHand, column, row);

        /// <summary>The Shuffle button.</summary>
        public static SimInput UseShuffle() => new SimInput(InputKind.UseShuffle, 0);

        /// <summary>A Super Shooter colour pick.</summary>
        public static SimInput UseSuperShooter(ColorId color) => new SimInput(InputKind.UseSuperShooter, color.Value);

        /// <summary>A tap on a Shooter in the temporary Slot row (D25).</summary>
        public static SimInput LaunchFromTemporarySlot(int index) => new SimInput(InputKind.LaunchFromTemporarySlot, index);

        /// <summary>The continue button after a loss (D25).</summary>
        public static SimInput Continue() => new SimInput(InputKind.Continue, 0);

        /// <summary>True when kind and both arguments match.</summary>
        public bool Equals(SimInput other) => Kind == other.Kind && Arg == other.Arg && Arg2 == other.Arg2;

        /// <summary>True when <paramref name="obj"/> is an equal SimInput.</summary>
        public override bool Equals(object obj) => obj is SimInput other && Equals(other);

        /// <summary>Hash consistent with <see cref="Equals(SimInput)"/>.</summary>
        public override int GetHashCode() => HashCode.Combine((int)Kind, Arg, Arg2);

        /// <summary>Formats as "Kind(Arg, Arg2)".</summary>
        public override string ToString() => $"{Kind}({Arg}, {Arg2})";

        /// <summary>Value equality.</summary>
        public static bool operator ==(SimInput left, SimInput right) => left.Equals(right);

        /// <summary>Value inequality.</summary>
        public static bool operator !=(SimInput left, SimInput right) => !left.Equals(right);
    }
}
