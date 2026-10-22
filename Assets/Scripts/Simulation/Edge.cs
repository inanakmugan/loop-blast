namespace LoopBlast.Simulation
{
    /// <summary>
    /// A side of the Conveyor. Each edge fires perpendicular into the Board
    /// (MECHANICS section 4): Bottom fires up, Right fires left, Top fires down,
    /// Left fires right.
    /// </summary>
    public enum Edge
    {
        /// <summary>Ridden left to right; rays go up a column.</summary>
        Bottom,

        /// <summary>Ridden bottom to top; rays go left along a row.</summary>
        Right,

        /// <summary>Ridden right to left; rays go down a column.</summary>
        Top,

        /// <summary>Ridden top to bottom; rays go right along a row.</summary>
        Left
    }
}
