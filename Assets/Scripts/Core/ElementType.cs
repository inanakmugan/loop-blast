namespace LoopBlast.Core
{
    /// <summary>
    /// The kinds of Board Element beyond Cubes (MECHANICS 3.1). Values are
    /// explicit and never renumbered; each later element module appends one
    /// member and its <see cref="ElementRules"/> cases.
    /// </summary>
    public enum ElementType
    {
        /// <summary>A rectangle of one Color that needs HitCount hits (MECHANICS 3.1, Level 30).</summary>
        HardPixel = 0,

        /// <summary>
        /// A 1x1 element without a Color that opens a Lock once it is released
        /// (MECHANICS 3.1, Level 40, D30, D35). Blocks every ray, is never hit,
        /// Hit Demand 0.
        /// </summary>
        Key = 1,

        /// <summary>
        /// A straight 1-Cell-thick bar of one Color with its own hit count that
        /// retracts toward its housing end as it is hit (MECHANICS 3.1, Level 55,
        /// D31, D37). Blocks every ray, accepts its own Color, Hit Demand = HitCount.
        /// </summary>
        Door = 2,

        /// <summary>
        /// A 3x3 block of one Color with a capacity, stored as HitCount, that puts
        /// destroyed Cubes of its Color back in place until the capacity runs out
        /// (MECHANICS 3.1, Level 70, D22, D38). Blocks every ray, is never hit,
        /// Hit Demand = HitCount.
        /// </summary>
        Pipe = 3,

        /// <summary>
        /// A rectangle of any size without a Color or hit count that is never
        /// hit and never removed (MECHANICS 3.1, Level 120, D39). Blocks every
        /// ray, accepts none, Hit Demand 0.
        /// </summary>
        Wall = 4,

        /// <summary>
        /// A bending path of orthogonally adjacent Cells of one Color, from a head
        /// (Cells[0]) to a nest (the last Cell), that retracts into its nest one
        /// Cell per hit (MECHANICS 3.1, Level 100, D31, D44). Blocks every ray,
        /// accepts its own Color, Hit Demand = path length, nest included.
        /// </summary>
        Snake = 5,

        /// <summary>
        /// A rectangle of any size without a Color over Cubes and empty Cells,
        /// with a count stored as HitCount (MECHANICS 3.1, Level 200, D42, D46).
        /// The only type that shares its Cells with the Cubes under it. While
        /// unbroken it blocks every ray and accepts none; every Cube destroyed
        /// anywhere lowers its count by 1, and at 0 it breaks. Hit Demand 0; the
        /// Cubes under it keep their own.
        /// </summary>
        Ice = 6,

        /// <summary>
        /// A rectangle of any size without a Color over Cubes and empty Cells,
        /// with a count stored as HitCount (D56). Shares its Cells with the
        /// Cubes under it like Ice; while unbroken it blocks every ray and
        /// accepts none. Each Hammer that lands lowers its count by 1, and at 0
        /// it breaks. Hit Demand 0; the Cubes under it keep their own. At most
        /// one per level.
        /// </summary>
        Plank = 7
    }
}
