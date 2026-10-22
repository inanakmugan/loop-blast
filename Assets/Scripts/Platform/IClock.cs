using System;

namespace LoopBlast.Platform
{
    /// <summary>
    /// Source of wall-clock time for Meta rules such as heart regeneration.
    /// Injected so those rules stay testable; the simulation never reads it.
    /// </summary>
    public interface IClock
    {
        /// <summary>Current time in UTC.</summary>
        DateTime UtcNow { get; }
    }
}
