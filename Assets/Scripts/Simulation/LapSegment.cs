namespace LoopBlast.Simulation
{
    /// <summary>
    /// One stretch of the lap in position units: a board column or row on an
    /// edge (a firing segment), or a corner or the gate (no firing). Entering a
    /// firing segment is one shot opportunity (MECHANICS section 4).
    /// </summary>
    public readonly struct LapSegment
    {
        /// <summary>The edge this segment lies on; null for corners and the gate.</summary>
        public Edge? Edge { get; }

        /// <summary>The column (Bottom, Top) or row (Right, Left) the ray enters; -1 when not firing.</summary>
        public int Index { get; }

        /// <summary>First lap position of the segment, inclusive.</summary>
        public int Start { get; }

        /// <summary>End lap position, exclusive. Equal to Start for a zero-length segment.</summary>
        public int End { get; }

        /// <summary>True when entering this segment gives a shot opportunity.</summary>
        public bool IsFiring => Edge.HasValue;

        /// <summary>Creates a segment; Index is forced to -1 when edge is null.</summary>
        public LapSegment(Edge? edge, int index, int start, int end)
        {
            Edge = edge;
            Index = edge.HasValue ? index : -1;
            Start = start;
            End = end;
        }

        /// <summary>Formats the edge, index and range, for test failure messages.</summary>
        public override string ToString() =>
            $"{(Edge.HasValue ? Edge.Value + " " + Index : "none")} [{Start}, {End})";
    }
}
