using System;

namespace LoopBlast.ImageToLevel
{
    /// <summary>
    /// The few non-trivial functions the colour conversion needs, built only
    /// from +, -, *, / and exact power-of-two scaling, which IEEE 754 rounds the
    /// same on every machine. Math.Pow and Math.Cbrt come from the C runtime and
    /// may differ in the last digit between Windows and the Linux CI, so a
    /// threshold comparison could flip; these cannot. Each root is a fixed
    /// number of Newton steps from a fixed start on a scaled argument.
    /// </summary>
    public static class DeterministicMath
    {
        // Newton steps from the start value 1 on an argument scaled into [1/8, 1) (cube root) or [1/32, 1) (fifth
        // root); the root then lies in [1/2, 1) and 12 steps reach full double precision with margin.
        private const int NewtonSteps = 12;
        private const double CubeScale = 8.0;
        private const double FifthScale = 32.0;
        private const double RootScaleFactor = 2.0;
        private const double Half = 0.5;

        /// <summary>The real cube root; negative arguments give negative roots.</summary>
        public static double Cbrt(double x)
        {
            if (x < 0)
            {
                return -Cbrt(-x);
            }

            if (x == 0 || double.IsNaN(x) || double.IsInfinity(x))
            {
                return x;
            }

            var scale = 1.0;
            while (x >= 1.0)
            {
                x /= CubeScale;
                scale *= RootScaleFactor;
            }

            while (x < 1.0 / CubeScale)
            {
                x *= CubeScale;
                scale /= RootScaleFactor;
            }

            var y = 1.0;
            for (var i = 0; i < NewtonSteps; i++)
            {
                y = (2.0 * y + x / (y * y)) / 3.0;
            }

            return y * scale;
        }

        /// <summary>The fifth root of a non-negative number.</summary>
        public static double FifthRoot(double x)
        {
            if (x < 0 || double.IsNaN(x))
            {
                throw new ArgumentOutOfRangeException(nameof(x), x, "Must not be negative.");
            }

            if (x == 0 || double.IsInfinity(x))
            {
                return x;
            }

            var scale = 1.0;
            while (x >= 1.0)
            {
                x /= FifthScale;
                scale *= RootScaleFactor;
            }

            while (x < 1.0 / FifthScale)
            {
                x *= FifthScale;
                scale /= RootScaleFactor;
            }

            var y = 1.0;
            for (var i = 0; i < NewtonSteps; i++)
            {
                var y2 = y * y;
                y = (4.0 * y + x / (y2 * y2)) / 5.0;
            }

            return y * scale;
        }

        /// <summary>x to the power 2.4 (the sRGB exponent) for x &gt;= 0, as x^2 times the fifth root of x^2.</summary>
        public static double Pow24(double x)
        {
            if (x < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(x), x, "Must not be negative.");
            }

            var square = x * x;
            return square * FifthRoot(square);
        }

        /// <summary>Rounds half up to a long with Math.Floor, which is exact.</summary>
        public static long RoundToLong(double x) => (long)Math.Floor(x + Half);

        /// <summary>Integer division rounded to nearest, halves away from zero; <paramref name="divisor"/> must be positive.</summary>
        public static long DivideRounded(long dividend, long divisor)
        {
            if (divisor <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(divisor), divisor, "Must be positive.");
            }

            return dividend >= 0
                ? (dividend + divisor / 2) / divisor
                : -((-dividend + divisor / 2) / divisor);
        }
    }
}
