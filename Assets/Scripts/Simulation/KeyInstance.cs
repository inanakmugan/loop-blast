using LoopBlast.Core;

namespace LoopBlast.Simulation
{
    /// <summary>Where a Key is in its life (MECHANICS 3.1, D30, D35, D36).</summary>
    public enum KeyPhase
    {
        /// <summary>Still in its Cell; blocks rays until a line to an edge is clear.</summary>
        OnBoard,

        /// <summary>Released, but no free front-row Lock was there; served again every tick.</summary>
        Waiting,

        /// <summary>On its way to <see cref="KeyInstance.TargetEntryId"/>; the Lock opens at <see cref="KeyInstance.ArrivalTick"/>.</summary>
        Flying,

        /// <summary>Opened its Lock.</summary>
        Used,

        /// <summary>Served when no Locked entry without a Key on its way was left (D36).</summary>
        Discarded
    }

    /// <summary>
    /// One Key of the level during play. Read-only outside the simulation;
    /// the view animates from the Key events, not from this.
    /// </summary>
    public sealed class KeyInstance
    {
        /// <summary>The Key's element id in the level.</summary>
        public int ElementId { get; }

        /// <summary>The Board Cell the Key started in.</summary>
        public Coord Cell { get; }

        /// <summary>Current phase.</summary>
        public KeyPhase Phase { get; internal set; }

        /// <summary>The Queue entry the Key flies to, or -1 unless Flying.</summary>
        public int TargetEntryId { get; internal set; } = -1;

        /// <summary>The tick its Lock opens, or -1 unless Flying.</summary>
        public int ArrivalTick { get; internal set; } = -1;

        // Release order among Keys; serves waiting Keys first-released first.
        internal int ReleaseOrder { get; set; } = -1;

        // True once KeyWaiting was emitted for the current wait.
        internal bool IsWaitingAnnounced { get; set; }

        internal KeyInstance(int elementId, Coord cell)
        {
            ElementId = elementId;
            Cell = cell;
            Phase = KeyPhase.OnBoard;
        }
    }
}
