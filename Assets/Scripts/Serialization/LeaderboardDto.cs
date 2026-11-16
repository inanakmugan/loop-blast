using System;

namespace LoopBlast.Serialization
{
    /// <summary>
    /// JSON shape of the leaderboard data file, Assets/Resources/Leaderboard/leaderboard.json (Module 36).
    /// Public fields because JsonUtility needs them; see <see cref="Meta.LeaderboardSettings"/> for their meaning.
    /// </summary>
    [Serializable]
    public sealed class LeaderboardDto
    {
        /// <summary>File format (<see cref="LeaderboardJson.FormatVersion"/>).</summary>
        public int formatVersion;

        /// <summary>The generator's seed.</summary>
        public int seed;

        /// <summary>Invented players.</summary>
        public int playerCount;

        /// <summary>Fewest levels completed.</summary>
        public int minLevels;

        /// <summary>Most levels completed.</summary>
        public int maxLevels;

        /// <summary>The player's row label.</summary>
        public string playerName = string.Empty;

        /// <summary>First halves of the invented names.</summary>
        public string[] firstWords = new string[0];

        /// <summary>Second halves of the invented names.</summary>
        public string[] secondWords = new string[0];
    }
}
