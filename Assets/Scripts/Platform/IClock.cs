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

        /// <summary>
        /// The device's current offset from UTC (local time = UTC + offset). The
        /// daily rewards day starts at local midnight through it; Meta rules take
        /// it as a parameter and never read the device themselves.
        /// </summary>
        TimeSpan LocalUtcOffset { get; }
    }
}
