using System;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// Holds a palette color the color picker is still changing, so a drag in
    /// the picker becomes one undo step instead of one per frame. The pick is
    /// due once its value has not changed for <see cref="CommitDelaySeconds"/>;
    /// the window also commits it early when the user does anything else. A
    /// pick belongs to the session version it started on, so an undo or a load
    /// in between drops it instead of writing it to the wrong draft. Times are
    /// passed in as seconds, so tests need no clock.
    /// </summary>
    public sealed class ColorPickBuffer
    {
        /// <summary>Quiet time after the last picker change before the pick is committed.</summary>
        public const double CommitDelaySeconds = 0.4;

        private double lastChangeTime;

        /// <summary>True while a pick waits to be committed.</summary>
        public bool HasPending { get; private set; }

        /// <summary>Palette index of the pending pick.</summary>
        public int Index { get; private set; }

        /// <summary>The pending color as #RRGGBB.</summary>
        public string Hex { get; private set; }

        /// <summary>Session version the pending pick started on.</summary>
        public int Version { get; private set; }

        /// <summary>
        /// The picker changed palette entry <paramref name="index"/> to
        /// <paramref name="hex"/> at <paramref name="now"/>. A pending pick for
        /// another entry or version must be committed first; this throws rather
        /// than silently dropping it.
        /// </summary>
        public void Change(int index, string hex, int version, double now)
        {
            if (hex == null)
            {
                throw new ArgumentNullException(nameof(hex));
            }

            if (HasPending && !IsPendingFor(index, version))
            {
                throw new InvalidOperationException($"A pick for palette entry {Index} is still pending; commit it first.");
            }

            HasPending = true;
            Index = index;
            Hex = hex;
            Version = version;
            lastChangeTime = now;
        }

        /// <summary>True when a pick is pending for entry <paramref name="index"/> on <paramref name="version"/>.</summary>
        public bool IsPendingFor(int index, int version) => HasPending && Index == index && Version == version;

        /// <summary>True when the pending pick has been unchanged for <see cref="CommitDelaySeconds"/>.</summary>
        public bool IsDue(double now) => HasPending && now - lastChangeTime >= CommitDelaySeconds;

        /// <summary>Hands out the pending pick and empties the buffer; throws when nothing is pending.</summary>
        public (int Index, string Hex, int Version) Take()
        {
            if (!HasPending)
            {
                throw new InvalidOperationException("No color pick is pending.");
            }

            HasPending = false;
            return (Index, Hex, Version);
        }

        /// <summary>Drops the pending pick without committing it.</summary>
        public void Clear() => HasPending = false;
    }
}
