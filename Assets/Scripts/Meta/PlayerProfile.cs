using System;

namespace LoopBlast.Meta
{
    /// <summary>
    /// The player's profile (Module 47, D82): a name and the avatar they picked. Without a pick
    /// (<see cref="NoAvatarChoice"/>) the menus show the avatar the name hashes to, so a new or older save still has a
    /// face. Meta does not know how many avatars the kit has; the UI treats a pick it has no picture for as no pick.
    /// Immutable.
    /// </summary>
    public sealed class PlayerProfile
    {
        /// <summary><see cref="AvatarChoice"/> when the player has not picked an avatar.</summary>
        public const int NoAvatarChoice = -1;

        /// <summary>Creates a profile; throws on an empty name or a choice below <see cref="NoAvatarChoice"/>.</summary>
        public PlayerProfile(string name, int avatarChoice)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentException("A player name cannot be empty.", nameof(name));
            }

            if (avatarChoice < NoAvatarChoice)
            {
                throw new ArgumentOutOfRangeException(nameof(avatarChoice), avatarChoice, "An avatar choice is an index or NoAvatarChoice.");
            }

            Name = name;
            AvatarChoice = avatarChoice;
        }

        /// <summary>A new player's profile: the default name and no avatar picked.</summary>
        public static PlayerProfile New(MetaConfig config) =>
            new PlayerProfile((config ?? throw new ArgumentNullException(nameof(config))).DefaultPlayerName, NoAvatarChoice);

        /// <summary>The shown name (clean under <see cref="PlayerName"/>).</summary>
        public string Name { get; }

        /// <summary>The picked avatar's index, or <see cref="NoAvatarChoice"/>.</summary>
        public int AvatarChoice { get; }

        /// <summary>Whether an avatar was picked.</summary>
        public bool HasAvatarChoice => AvatarChoice != NoAvatarChoice;

        /// <summary>Copy with another name.</summary>
        public PlayerProfile WithName(string value) => new PlayerProfile(value, AvatarChoice);

        /// <summary>Copy with another avatar choice.</summary>
        public PlayerProfile WithAvatarChoice(int value) => new PlayerProfile(Name, value);
    }
}
