using System;
using LoopBlast.Platform;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The device clock (Module 31): the only wall-clock read in the game. Meta
    /// rules get time through <see cref="IClock"/> from the app root; the
    /// simulation never reads it. Module 36: in a WebGL player the local offset
    /// comes from the browser (Assets/Plugins/WebGL/LoopBlastClock.jslib, read on
    /// every call so a daylight saving change during a session counts), because
    /// .NET's time zone there may be UTC whatever the browser says; everywhere
    /// else it is .NET's <see cref="TimeZoneInfo.Local"/>. The app root logs both
    /// once in development builds.
    /// </summary>
    public sealed class SystemClock : IClock
    {
        /// <summary>Where <see cref="LocalUtcOffset"/> comes from on this platform, for the development log.</summary>
        public const string BrowserSource = "browser";

        /// <summary>The other source, .NET's local time zone.</summary>
        public const string DotNetSource = ".NET";

        /// <inheritdoc />
        public DateTime UtcNow => DateTime.UtcNow;

        /// <inheritdoc />
        public TimeSpan LocalUtcOffset => IsBrowserOffsetUsed ? BrowserOffset : DotNetOffset;

        /// <summary>.NET's offset of the local time zone now.</summary>
        public TimeSpan DotNetOffset => TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow);

        /// <summary>Whether this build reads the browser's offset (a WebGL player).</summary>
        public bool IsBrowserOffsetUsed
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }

        /// <summary>The browser's offset now; outside a WebGL player there is no browser and this is .NET's.</summary>
        public TimeSpan BrowserOffset
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return TimeSpan.FromMinutes(LoopBlast_LocalUtcOffsetMinutes());
#else
                return DotNetOffset;
#endif
            }
        }

        /// <summary>The source <see cref="LocalUtcOffset"/> reads.</summary>
        public string Source => IsBrowserOffsetUsed ? BrowserSource : DotNetSource;

#if UNITY_WEBGL && !UNITY_EDITOR
        // LoopBlastClock.jslib: minutes east of UTC, -new Date().getTimezoneOffset().
        [DllImport("__Internal")]
        private static extern int LoopBlast_LocalUtcOffsetMinutes();
#endif
    }
}
