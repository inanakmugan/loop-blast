using System;
using System.Globalization;
using LoopBlast.Platform;

namespace LoopBlast.UI
{
    /// <summary>What the hearts part of the top bar and the Heart refill dialog show.</summary>
    public readonly struct HeartStatus : IEquatable<HeartStatus>
    {
        /// <summary>Creates a status.</summary>
        public HeartStatus(int count, bool isFull, bool isUnlimited, int secondsLeft)
        {
            Count = count;
            IsFull = isFull;
            IsUnlimited = isUnlimited;
            SecondsLeft = secondsLeft;
        }

        /// <summary>Hearts now, regeneration included.</summary>
        public int Count { get; }

        /// <summary>At the cap: no countdown, no "+".</summary>
        public bool IsFull { get; }

        /// <summary>Unlimited hearts are running.</summary>
        public bool IsUnlimited { get; }

        /// <summary>Whole seconds to the next heart, or to the end of unlimited hearts; 0 when full.</summary>
        public int SecondsLeft { get; }

        /// <summary>The "+" that opens Heart refill shows: below the cap and not unlimited.</summary>
        public bool CanAddHearts => !IsFull && !IsUnlimited;

        /// <summary>The number on the heart: the count, or the infinity sign while unlimited.</summary>
        public string CountText => IsUnlimited ? TopBarPresenter.UnlimitedSign : Count.ToString(CultureInfo.InvariantCulture);

        /// <summary>The line next to the heart: "MAX", or the countdown to the next heart or to the end of unlimited hearts.</summary>
        public string TimerText => IsUnlimited || !IsFull ? TopBarPresenter.Countdown(SecondsLeft) : TopBarPresenter.MaxText;

        /// <inheritdoc />
        public bool Equals(HeartStatus other) =>
            Count == other.Count && IsFull == other.IsFull && IsUnlimited == other.IsUnlimited && SecondsLeft == other.SecondsLeft;

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is HeartStatus other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => ((Count * 397 ^ SecondsLeft) * 31 + (IsFull ? 1 : 0)) * 31 + (IsUnlimited ? 1 : 0);
    }

    /// <summary>
    /// The map's top bar (Module 31): hearts with "MAX" or a countdown and a
    /// "+" below the cap, and the coin count. Reads MetaSession and the clock;
    /// a view polls it each frame and redraws only when the status changed,
    /// which happens at most once a second.
    /// </summary>
    public sealed class TopBarPresenter
    {
        /// <summary>Shown next to full hearts (STRINGS hearts_max).</summary>
        public const string MaxText = "MAX";

        /// <summary>
        /// Shown on the heart while unlimited hearts run: the display font's own 8 lying on its side (a TextMesh Pro tag),
        /// because no font of the game has an infinity character (Module 54).
        /// </summary>
        public const string UnlimitedSign = "<rotate=90>8</rotate>";

        private const int SecondsPerMinute = 60;
        private const int SecondsPerHour = 3600;

        private readonly MetaSession session;
        private readonly IClock clock;

        /// <summary>Creates the presenter over <paramref name="session"/> and <paramref name="clock"/>.</summary>
        public TopBarPresenter(MetaSession session, IClock clock)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        /// <summary>Coins in the wallet.</summary>
        public int Coins => session.State.Wallet.Coins;

        /// <summary>The hearts status now.</summary>
        public HeartStatus Hearts() => StatusOf(session, clock.UtcNow);

        /// <summary>The hearts status of <paramref name="session"/> at <paramref name="nowUtc"/>; shared with Heart refill.</summary>
        public static HeartStatus StatusOf(MetaSession session, DateTime nowUtc)
        {
            var config = session.Config;
            var hearts = session.State.Hearts;
            var count = hearts.CountAt(config, nowUtc);
            var isFull = count >= config.MaxHearts;
            if (hearts.IsUnlimited(nowUtc))
            {
                return new HeartStatus(count, isFull, true, SecondsUntil(hearts.UnlimitedUntilUtc, nowUtc));
            }

            var next = hearts.NextHeartAtUtc(config, nowUtc);
            return new HeartStatus(count, isFull, false, next.HasValue ? SecondsUntil(next.Value, nowUtc) : 0);
        }

        /// <summary>"m:ss" below an hour, "h:mm:ss" from an hour; negative reads as 0.</summary>
        public static string Countdown(int seconds)
        {
            var total = Math.Max(0, seconds);
            var hours = total / SecondsPerHour;
            var minutes = total % SecondsPerHour / SecondsPerMinute;
            var rest = total % SecondsPerMinute;
            return hours > 0
                ? string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}", hours, minutes, rest)
                : string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", minutes, rest);
        }

        // Rounded up, so the countdown never shows 0:00 while the heart has not arrived.
        private static int SecondsUntil(DateTime atUtc, DateTime nowUtc)
        {
            var ticks = (atUtc - nowUtc).Ticks;
            if (ticks <= 0)
            {
                return 0;
            }

            return (int)Math.Min(int.MaxValue, (ticks + TimeSpan.TicksPerSecond - 1) / TimeSpan.TicksPerSecond);
        }
    }
}
