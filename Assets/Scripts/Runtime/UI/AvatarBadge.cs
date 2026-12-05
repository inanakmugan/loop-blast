namespace LoopBlast.UI
{
    /// <summary>
    /// The Leaderboard's avatar slot until avatars exist (Module 46, D81): a disc tinted by a stable hash of the player's
    /// name, with the name's initial on it. The hash is 32-bit FNV-1a over the name's UTF-16 code units, so the same name
    /// gets the same colour on every run, platform and build (no Random, no string.GetHashCode, whose value is not
    /// stable across runs). Module 48 replaces the initial with the avatar picture in the same slot.
    /// </summary>
    public static class AvatarBadge
    {
        private const uint FnvOffsetBasis = 2166136261;
        private const uint FnvPrime = 16777619;

        /// <summary>The 32-bit FNV-1a hash of <paramref name="name"/>'s UTF-16 code units; null hashes as "".</summary>
        public static uint Hash(string name)
        {
            var hash = FnvOffsetBasis;
            if (name == null)
            {
                return hash;
            }

            unchecked
            {
                for (var i = 0; i < name.Length; i++)
                {
                    hash = (hash ^ name[i]) * FnvPrime;
                }
            }

            return hash;
        }

        /// <summary>
        /// The colour index of <paramref name="name"/> in a list of <paramref name="colorCount"/> colours: the hash modulo
        /// the count. Throws when the list is empty (UiConfig validation keeps it filled).
        /// </summary>
        public static int ColorIndex(string name, int colorCount)
        {
            if (colorCount < 1)
            {
                throw new System.ArgumentOutOfRangeException(nameof(colorCount), colorCount, "The avatar colour list is empty.");
            }

            return (int)(Hash(name) % (uint)colorCount);
        }

        /// <summary>
        /// The initial shown on the disc: the first letter or digit of <paramref name="name"/>, upper case (invariant). An
        /// empty or null name, or one with no letter or digit, gives "": the disc shows without a letter.
        /// </summary>
        public static string Initial(string name)
        {
            if (name == null)
            {
                return string.Empty;
            }

            for (var i = 0; i < name.Length; i++)
            {
                if (char.IsLetterOrDigit(name[i]))
                {
                    return char.ToUpperInvariant(name[i]).ToString();
                }
            }

            return string.Empty;
        }
    }
}
