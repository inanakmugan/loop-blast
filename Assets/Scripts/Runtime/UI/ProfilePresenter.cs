using System;
using System.Globalization;
using LoopBlast.Platform;

namespace LoopBlast.UI
{
    /// <summary>
    /// The Profile dialog (Module 47, D82): the player's avatar, name and the avatar picker, and two stats, levels
    /// completed and the best win streak. A picked avatar is saved at once. Module 47 third follow-up: Edit opens the
    /// in-game "Your name" dialog (<see cref="NameEditPresenter"/>), and its Save hands the typed text to
    /// <see cref="Rename"/>, which applies the Meta name rules and saves; an empty field keeps the name. Reads and writes
    /// only through MetaSession; the view redraws from its values.
    /// </summary>
    public sealed class ProfilePresenter
    {
        /// <summary>The dialog's title.</summary>
        public const string Title = "Profile";

        /// <summary>The Edit button's label.</summary>
        public const string EditLabel = "Edit";

        /// <summary>The first stat's label.</summary>
        public const string LevelsLabel = "Levels completed";

        /// <summary>The second stat's label.</summary>
        public const string StreakLabel = "Best win streak";

        private readonly MetaSession session;

        /// <summary>
        /// Creates the presenter over <paramref name="session"/> with <paramref name="avatarCount"/> avatars to pick from
        /// (the kit's). Throws when there are none.
        /// </summary>
        public ProfilePresenter(MetaSession session, int avatarCount)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            if (avatarCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(avatarCount), avatarCount, "The picker needs at least one avatar.");
            }

            AvatarCount = avatarCount;
        }

        /// <summary>How many avatars the picker shows.</summary>
        public int AvatarCount { get; }

        /// <summary>The player's name.</summary>
        public string Name => session.State.Profile.Name;

        /// <summary>The most characters a name holds (the name dialog's limit).</summary>
        public int NameMaxLength => session.Config.PlayerNameMaxLength;

        /// <summary>The player's avatar: their choice, or their name's avatar without one (<see cref="AvatarBadge.PlayerAvatarIndex"/>).</summary>
        public int AvatarIndex => AvatarBadge.PlayerAvatarIndex(session.State.Profile.AvatarChoice, Name, AvatarCount);

        /// <summary>Levels completed (the highest level won, as on the Leaderboard).</summary>
        public int LevelsCompleted => session.State.Progression.HighestCompleted;

        /// <summary>The highest Win Streak reached.</summary>
        public int BestWinStreak => session.BestWinStreak;

        /// <summary>The first stat's number.</summary>
        public string LevelsText => LevelsCompleted.ToString(CultureInfo.InvariantCulture);

        /// <summary>The second stat's number.</summary>
        public string StreakText => BestWinStreak.ToString(CultureInfo.InvariantCulture);

        /// <summary>
        /// The name dialog's Save: <paramref name="typed"/> under the name rules (<see cref="LoopBlast.Meta.PlayerName.Apply"/>:
        /// trimmed, an empty field keeps the name) and saved. Returns whether the name changed.
        /// </summary>
        public bool Rename(string typed) => session.SetPlayerName(typed ?? string.Empty);

        /// <summary>
        /// Picks avatar <paramref name="index"/> and saves it; returns whether the shown avatar changed. Throws outside
        /// 0..<see cref="AvatarCount"/> - 1.
        /// </summary>
        public bool Pick(int index)
        {
            if (index < 0 || index >= AvatarCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, $"An avatar is 0..{AvatarCount - 1}.");
            }

            var before = AvatarIndex;
            session.SetAvatarChoice(index);
            return before != index;
        }
    }
}
