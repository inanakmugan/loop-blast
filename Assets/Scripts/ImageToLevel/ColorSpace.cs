using System;
using System.Globalization;

namespace LoopBlast.ImageToLevel
{
    /// <summary>
    /// sRGB, linear light and OKLab. Linear light is an integer 0..<see cref="LinearMax"/>
    /// from a 256-entry table, so averaging is exact integer arithmetic; OKLab
    /// follows Björn Ottosson's definition (linear sRGB, matrix M1, cube root,
    /// matrix M2) with the roots of <see cref="DeterministicMath"/>. The matrix
    /// and transfer-curve values are the published constants of the colour
    /// spaces, not tunables.
    /// </summary>
    public static class ColorSpace
    {
        /// <summary>Linear light of a full channel.</summary>
        public const int LinearMax = 65535;

        private const int ByteMax = 255;
        private const int ByteCount = 256;

        // sRGB transfer curve (IEC 61966-2-1).
        private const double SrgbLinearLimit = 0.04045;
        private const double SrgbLinearSlope = 12.92;
        private const double SrgbOffset = 0.055;
        private const double SrgbScale = 1.055;

        // OKLab M1 (linear sRGB to LMS) and M2 (LMS' to Lab).
        private const double M1Lr = 0.4122214708, M1Lg = 0.5363325363, M1Lb = 0.0514459929;
        private const double M1Mr = 0.2119034982, M1Mg = 0.6806995451, M1Mb = 0.1073969566;
        private const double M1Sr = 0.0883024619, M1Sg = 0.2817188376, M1Sb = 0.6299787005;
        private const double M2Ll = 0.2104542553, M2Lm = 0.7936177850, M2Ls = -0.0040720468;
        private const double M2Al = 1.9779984951, M2Am = -2.4285922050, M2As = 0.4505937099;
        private const double M2Bl = 0.0259040371, M2Bm = 0.7827717662, M2Bs = -0.8086757660;

        // Immutable once built: never written after construction.
        private static readonly int[] LinearOfByte = BuildLinearTable();

        /// <summary>Linear light 0..<see cref="LinearMax"/> of an sRGB channel byte.</summary>
        public static int ToLinear(byte channel) => LinearOfByte[channel];

        /// <summary>The sRGB byte whose linear light is nearest <paramref name="linear"/> (the lower byte on a tie).</summary>
        public static byte ToSrgb(int linear)
        {
            if (linear <= 0)
            {
                return 0;
            }

            if (linear >= LinearMax)
            {
                return ByteMax;
            }

            // The table rises strictly; find the first entry at or above the value, then the nearer neighbour.
            var low = 0;
            var high = ByteMax;
            while (low < high)
            {
                var mid = (low + high) / 2;
                if (LinearOfByte[mid] < linear)
                {
                    low = mid + 1;
                }
                else
                {
                    high = mid;
                }
            }

            if (low > 0 && linear - LinearOfByte[low - 1] <= LinearOfByte[low] - linear)
            {
                return (byte)(low - 1);
            }

            return (byte)low;
        }

        /// <summary>OKLab of a linear-light colour (each channel 0..<see cref="LinearMax"/>).</summary>
        public static OkLabColor ToOkLab(int linearR, int linearG, int linearB)
        {
            var r = (double)linearR / LinearMax;
            var g = (double)linearG / LinearMax;
            var b = (double)linearB / LinearMax;
            var l = DeterministicMath.Cbrt(M1Lr * r + M1Lg * g + M1Lb * b);
            var m = DeterministicMath.Cbrt(M1Mr * r + M1Mg * g + M1Mb * b);
            var s = DeterministicMath.Cbrt(M1Sr * r + M1Sg * g + M1Sb * b);
            return new OkLabColor(
                (int)DeterministicMath.RoundToLong((M2Ll * l + M2Lm * m + M2Ls * s) * OkLabColor.Scale),
                (int)DeterministicMath.RoundToLong((M2Al * l + M2Am * m + M2As * s) * OkLabColor.Scale),
                (int)DeterministicMath.RoundToLong((M2Bl * l + M2Bm * m + M2Bs * s) * OkLabColor.Scale));
        }

        /// <summary>OKLab of an sRGB colour.</summary>
        public static OkLabColor ToOkLab(byte r, byte g, byte b) => ToOkLab(ToLinear(r), ToLinear(g), ToLinear(b));

        /// <summary>OKLab of "#RRGGBB"; throws FormatException for anything else.</summary>
        public static OkLabColor ToOkLab(string hex)
        {
            ParseHex(hex, out var r, out var g, out var b);
            return ToOkLab(r, g, b);
        }

        /// <summary>Reads "#RRGGBB"; throws FormatException for anything else.</summary>
        public static void ParseHex(string hex, out byte r, out byte g, out byte b)
        {
            if (!TryParseHex(hex, out r, out g, out b))
            {
                throw new FormatException($"'{hex}' is not a colour of the form #RRGGBB.");
            }
        }

        /// <summary>Reads "#RRGGBB" (either case); false for anything else.</summary>
        public static bool TryParseHex(string hex, out byte r, out byte g, out byte b)
        {
            r = g = b = 0;
            if (hex == null || hex.Length != 7 || hex[0] != '#')
            {
                return false;
            }

            if (!int.TryParse(hex.Substring(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
            {
                return false;
            }

            r = (byte)(value >> 16);
            g = (byte)(value >> 8);
            b = (byte)value;
            return true;
        }

        /// <summary>"#RRGGBB" in upper case.</summary>
        public static string FormatHex(byte r, byte g, byte b) =>
            string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", r, g, b);

        private static int[] BuildLinearTable()
        {
            var table = new int[ByteCount];
            for (var i = 0; i < ByteCount; i++)
            {
                var c = (double)i / ByteMax;
                var linear = c <= SrgbLinearLimit ? c / SrgbLinearSlope : DeterministicMath.Pow24((c + SrgbOffset) / SrgbScale);
                table[i] = (int)DeterministicMath.RoundToLong(linear * LinearMax);
            }

            return table;
        }
    }
}
