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
        HardPixel = 0
    }
}
