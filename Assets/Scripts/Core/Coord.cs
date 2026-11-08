using System;
using System.Globalization;


namespace LoopBlast.Core
{
    /// <summary>
    /// An integer grid position (column X, row Y). Engine-free assemblies use it
    /// instead of <c>Vector2Int</c> so board logic compiles without engine types.
    /// Immutable and compared by value.
    /// </summary>
    public readonly struct Coord : IEquatable<Coord>
    {
        /// <summary>The origin, (0, 0).</summary>
        public static Coord Zero => new Coord(0, 0);

        /// <summary>Column index.</summary>
        public int X { get; }

        /// <summary>Row index.</summary>
        public int Y { get; }

        /// <summary>Creates a position from a column and a row.</summary>
        public Coord(int x, int y)
        {
            X = x;
            Y = y;
        }

        /// <summary>
        /// Returns a new position moved by the given deltas. This is the only
        /// arithmetic Coord offers; the original value is unchanged.
        /// </summary>
        public Coord Offset(int dx, int dy) => new Coord(X + dx, Y + dy);

        /// <summary>True when both components are equal.</summary>
        public bool Equals(Coord other) => X == other.X && Y == other.Y;

        /// <summary>True when <paramref name="obj"/> is a Coord with equal components.</summary>
        public override bool Equals(object obj) => obj is Coord other && Equals(other);

        /// <summary>
        /// Hash consistent with <see cref="Equals(Coord)"/>: a fixed function of
        /// X and Y, the same in every process (L7), unlike HashCode.Combine,
        /// which is seeded per process. Keeps any Coord-keyed set ordering
        /// identical between runs, the Editor and a build.
        /// </summary>
        public override int GetHashCode() => unchecked((X * HashMultiplier) ^ Y);

        // A prime that spreads small board coordinates apart.
        private const int HashMultiplier = 397;

        /// <summary>Formats as "(x, y)", culture-invariant, for diagnostics and error messages.</summary>
        public override string ToString() => string.Format(CultureInfo.InvariantCulture, "({0}, {1})", X, Y);

        /// <summary>Value equality.</summary>
        public static bool operator ==(Coord left, Coord right) => left.Equals(right);

        /// <summary>Value inequality.</summary>
        public static bool operator !=(Coord left, Coord right) => !left.Equals(right);
    }
}
