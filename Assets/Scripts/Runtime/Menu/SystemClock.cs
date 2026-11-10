using System;
using LoopBlast.Platform;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The device clock (Module 31): the only wall-clock read in the game. Meta
    /// rules get time through <see cref="IClock"/> from the app root; the
    /// simulation never reads it. On WebGL the browser may report the time zone
    /// as UTC, so <see cref="LocalUtcOffset"/> reads 0 there; the app root logs it
    /// once in development builds (a .jslib may follow in Module 34).
    /// </summary>
    public sealed class SystemClock : IClock
    {
        /// <inheritdoc />
        public DateTime UtcNow => DateTime.UtcNow;

        /// <inheritdoc />
        public TimeSpan LocalUtcOffset => TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow);
    }
}
