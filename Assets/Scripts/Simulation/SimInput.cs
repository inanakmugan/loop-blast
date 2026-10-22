using System;

namespace LoopBlast.Simulation
{
    /// <summary>What a player tap asks for. Boosters are added in Phase 6.</summary>
    public enum InputKind
    {
        /// <summary>Launch the front Shooter (or its linked group) of Queue column Arg.</summary>
        LaunchFromQueue,

        /// <summary>Relaunch the Shooter (or its linked group) parked in Slot Arg.</summary>
        LaunchFromSlot
    }

    /// <summary>
    /// One player tap, applied at the tick it is passed to <see cref="Sim.Step"/>.
    /// The argument is not range-checked here: out-of-range taps are valid input
    /// that the simulation rejects with a reason.
    /// </summary>
    public readonly struct SimInput : IEquatable<SimInput>
    {
        /// <summary>What the tap asks for.</summary>
        public InputKind Kind { get; }

        /// <summary>Queue column or Slot index, depending on <see cref="Kind"/>.</summary>
        public int Arg { get; }

        /// <summary>Creates an input; throws for an undefined kind (a programming error, not a player error).</summary>
        public SimInput(InputKind kind, int arg)
        {
            if (!Enum.IsDefined(typeof(InputKind), kind))
            {
                throw new ArgumentOutOfRangeException(nameof(kind), kind, $"{nameof(InputKind)} must be a defined value.");
            }

            Kind = kind;
            Arg = arg;
        }

        /// <summary>A tap on the front Shooter of a Queue column.</summary>
        public static SimInput LaunchFromQueue(int column) => new SimInput(InputKind.LaunchFromQueue, column);

        /// <summary>A tap on a parked Shooter.</summary>
        public static SimInput LaunchFromSlot(int slotIndex) => new SimInput(InputKind.LaunchFromSlot, slotIndex);

        /// <summary>True when kind and argument match.</summary>
        public bool Equals(SimInput other) => Kind == other.Kind && Arg == other.Arg;

        /// <summary>True when <paramref name="obj"/> is an equal SimInput.</summary>
        public override bool Equals(object obj) => obj is SimInput other && Equals(other);

        /// <summary>Hash consistent with <see cref="Equals(SimInput)"/>.</summary>
        public override int GetHashCode() => HashCode.Combine((int)Kind, Arg);

        /// <summary>Formats as "Kind(Arg)".</summary>
        public override string ToString() => $"{Kind}({Arg})";

        /// <summary>Value equality.</summary>
        public static bool operator ==(SimInput left, SimInput right) => left.Equals(right);

        /// <summary>Value inequality.</summary>
        public static bool operator !=(SimInput left, SimInput right) => !left.Equals(right);
    }
}
