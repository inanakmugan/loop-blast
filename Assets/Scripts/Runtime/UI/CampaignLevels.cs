using System.Globalization;

namespace LoopBlast.UI
{
    /// <summary>
    /// The one mapping between a campaign level number and its level file name
    /// (level_001 to level_050 under Resources/Levels): the map plays a number,
    /// the Game scene loads a name.
    /// </summary>
    public static class CampaignLevels
    {
        /// <summary>File name prefix of campaign levels.</summary>
        public const string Prefix = "level_";

        /// <summary>Digits of the number in a file name.</summary>
        public const int NumberDigits = 3;

        /// <summary>The file name of campaign level <paramref name="level"/> (1 gives "level_001").</summary>
        public static string IdOf(int level) =>
            Prefix + level.ToString("D" + NumberDigits.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);

        /// <summary>
        /// The level number of a campaign file name: <see cref="Prefix"/> then exactly
        /// <see cref="NumberDigits"/> digits, above 0. False for every other name (dev levels).
        /// </summary>
        public static bool TryParse(string id, out int level)
        {
            level = 0;
            if (id == null || id.Length != Prefix.Length + NumberDigits || !id.StartsWith(Prefix, System.StringComparison.Ordinal))
            {
                return false;
            }

            var number = 0;
            for (var i = Prefix.Length; i < id.Length; i++)
            {
                var c = id[i];
                if (c < '0' || c > '9')
                {
                    return false;
                }

                number = number * 10 + (c - '0');
            }

            if (number == 0)
            {
                return false;
            }

            level = number;
            return true;
        }
    }
}
