using System;
using System.Globalization;

namespace LoopBlast.ImageToLevel
{
    /// <summary>
    /// An OKLab colour in fixed point: L, a and b times <see cref="Scale"/>,
    /// rounded. The pipeline converts each colour once and then works in
    /// integers only, so clustering, distances and thresholds give the same
    /// answer on every machine and in any summation order.
    /// </summary>
    public readonly struct OkLabColor : IEquatable<OkLabColor>
    {
        /// <summary>Fixed-point units per OKLab unit: L runs 0..10000, a and b about -4000..4000.</summary>
        public const int Scale = 10000;

        /// <summary>Lightness times <see cref="Scale"/>.</summary>
        public int L { get; }

        /// <summary>Green-red axis times <see cref="Scale"/>.</summary>
        public int A { get; }

        /// <summary>Blue-yellow axis times <see cref="Scale"/>.</summary>
        public int B { get; }

        /// <summary>Creates the colour from fixed-point components.</summary>
        public OkLabColor(int l, int a, int b)
        {
            L = l;
            A = a;
            B = b;
        }

        /// <summary>Squared Euclidean distance in fixed-point units.</summary>
        public long DistanceSquared(OkLabColor other)
        {
            long dl = L - other.L;
            long da = A - other.A;
            long db = B - other.B;
            return dl * dl + da * da + db * db;
        }

        /// <summary>Euclidean distance in OKLab units (0.1 is a clearly visible difference).</summary>
        public double Distance(OkLabColor other) => Math.Sqrt(DistanceSquared(other)) / Scale;

        /// <summary>An OKLab distance threshold as a squared fixed-point distance, for comparing against <see cref="DistanceSquared"/>.</summary>
        public static long ThresholdSquared(double distance)
        {
            var units = DeterministicMath.RoundToLong(distance * Scale);
            return units * units;
        }

        /// <inheritdoc />
        public bool Equals(OkLabColor other) => L == other.L && A == other.A && B == other.B;

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is OkLabColor other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => (L * 397 ^ A) * 397 ^ B;

        /// <summary>"L 0.627 a 0.225 b 0.126".</summary>
        public override string ToString() => string.Format(
            CultureInfo.InvariantCulture, "L {0:0.000} a {1:0.000} b {2:0.000}", (double)L / Scale, (double)A / Scale, (double)B / Scale);
    }
}
