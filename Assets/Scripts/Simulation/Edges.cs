using System;
using System.Collections.Generic;

namespace LoopBlast.Simulation
{
    /// <summary>The four Conveyor edges in lap order, as one immutable list shared by every scan over all rays (R2).</summary>
    public static class Edges
    {
        /// <summary>Bottom, Right, Top, Left. Read-only.</summary>
        public static IReadOnlyList<Edge> All { get; } = Array.AsReadOnly(new[] { Edge.Bottom, Edge.Right, Edge.Top, Edge.Left });
    }
}
