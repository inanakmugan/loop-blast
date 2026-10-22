using System;
using System.Globalization;

namespace LoopBlast.Core
{
    /// <summary>
    /// A Color as a 0-based index into the level's <see cref="Palette"/>. Colors are
    /// exact (MECHANICS section 3), so equality is plain index equality.
    /// </summary>
    public readonly struct ColorId : IEquatable<ColorId>
    {
        /// <summary>Index into <see cref="Palette.Entries"/>. Never negative.</summary>
        public int Value { get; }

        /// <summary>Creates a color index; throws for negative values.</summary>
        public ColorId(int value)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "ColorId must not be negative.");
            }

            Value = value;
        }

        /// <summary>True when both refer to the same palette index.</summary>
        public bool Equals(ColorId other) => Value == other.Value;

        /// <summary>True when <paramref name="obj"/> is a ColorId with the same index.</summary>
        public override bool Equals(object obj) => obj is ColorId other && Equals(other);

        /// <summary>Hash consistent with <see cref="Equals(ColorId)"/>.</summary>
        public override int GetHashCode() => Value;

        /// <summary>Formats as "Color{Value}", for diagnostics and error messages.</summary>
        public override string ToString() => "Color" + Value.ToString(CultureInfo.InvariantCulture);

        /// <summary>Value equality.</summary>
        public static bool operator ==(ColorId left, ColorId right) => left.Equals(right);

        /// <summary>Value inequality.</summary>
        public static bool operator !=(ColorId left, ColorId right) => !left.Equals(right);
    }
}
