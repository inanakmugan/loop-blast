namespace LoopBlast.UI
{
    /// <summary>
    /// Which avatar a name shows (Module 46, D81; Module 47, D82). The hash is 32-bit FNV-1a over the name's UTF-16 code
    /// units, so the same name gets the same avatar on every run, platform and build (no Random, no string.GetHashCode,
    /// whose value is not stable across runs). Module 47: the hash picks one of the kit's avatars instead of a disc
    /// colour, and the initial is gone; the player's own avatar is their choice, or their name's avatar without one.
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
        /// The avatar of <paramref name="name"/> among <paramref name="avatarCount"/>: the hash modulo the count. Throws when
        /// there are no avatars (the kit set refuses to start without them).
        /// </summary>
        public static int AvatarIndex(string name, int avatarCount)
        {
            if (avatarCount < 1)
            {
                throw new System.ArgumentOutOfRangeException(nameof(avatarCount), avatarCount, "There are no avatars.");
            }

            return (int)(Hash(name) % (uint)avatarCount);
        }

        /// <summary>
        /// The player's avatar: <paramref name="choice"/> when it is one of the <paramref name="avatarCount"/> avatars,
        /// otherwise (no choice yet, an older save, a choice the kit has no picture for) the avatar of
        /// <paramref name="name"/>.
        /// </summary>
        public static int PlayerAvatarIndex(int choice, string name, int avatarCount) =>
            choice >= 0 && choice < avatarCount ? choice : AvatarIndex(name, avatarCount);
    }
}
