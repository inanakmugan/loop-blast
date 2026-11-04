using System;
using LoopBlast.Platform;

namespace LoopBlast.Tests
{
    /// <summary>Hand-driven clock for time-based Meta tests.</summary>
    public sealed class FakeClock : IClock
    {
        /// <summary>Starts at <paramref name="startUtc"/>.</summary>
        public FakeClock(DateTime startUtc)
        {
            UtcNow = startUtc;
        }

        /// <inheritdoc />
        public DateTime UtcNow { get; private set; }

        /// <inheritdoc />
        public TimeSpan LocalUtcOffset { get; set; }

        /// <summary>Moves the clock (backwards too).</summary>
        public void Advance(TimeSpan delta) => UtcNow += delta;

        /// <summary>Sets the clock.</summary>
        public void Set(DateTime utc) => UtcNow = utc;
    }

    /// <summary>Test-only save store holding the last snapshot in memory.</summary>
    public sealed class InMemorySaveStore : ISaveStore
    {
        private MetaState saved;

        /// <summary>Number of Save calls.</summary>
        public int SaveCount { get; private set; }

        /// <inheritdoc />
        public bool TryLoad(out MetaState state)
        {
            state = saved;
            return saved != null;
        }

        /// <inheritdoc />
        public void Save(MetaState state)
        {
            saved = state;
            SaveCount++;
        }

        /// <inheritdoc />
        public void Delete() => saved = null;
    }

    /// <summary>Shared fixed times for Meta tests.</summary>
    public static class MetaTime
    {
        /// <summary>A fixed start, 2026-03-02 10:00 UTC.</summary>
        public static readonly DateTime Start = new DateTime(2026, 3, 2, 10, 0, 0, DateTimeKind.Utc);
    }
}
