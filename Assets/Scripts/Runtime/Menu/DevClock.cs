#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using LoopBlast.Platform;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Development tool only (Module 37): the device clock moved forward by an offset, so the Dev panel's Next
    /// season can start the next Pixel Pass season without waiting. It wraps <see cref="SystemClock"/>, the only
    /// wall-clock read, and exists only in the Editor and development builds: a release build has no such type and
    /// the app root uses SystemClock directly. The offset lasts for the run and moves hearts and daily rewards too.
    /// </summary>
    public sealed class DevClock : IClock
    {
        private readonly IClock inner;

        /// <summary>Wraps <paramref name="inner"/> with no offset.</summary>
        public DevClock(IClock inner)
        {
            this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
        }

        /// <summary>How far this clock runs ahead of the device.</summary>
        public TimeSpan Offset { get; private set; }

        /// <inheritdoc />
        public DateTime UtcNow => inner.UtcNow + Offset;

        /// <inheritdoc />
        public TimeSpan LocalUtcOffset => inner.LocalUtcOffset;

        /// <summary>Moves the clock forward so it reads <paramref name="targetUtc"/> now; a time already passed changes nothing.</summary>
        public void JumpTo(DateTime targetUtc)
        {
            var ahead = targetUtc - UtcNow;
            if (ahead > TimeSpan.Zero)
            {
                Offset += ahead;
            }
        }
    }
}
#endif
