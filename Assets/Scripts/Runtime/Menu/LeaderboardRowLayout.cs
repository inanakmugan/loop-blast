using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The leaderboard on the kit (Module 42, D76), pure: which ranks show a medal, how tall it is, where the rank number
    /// sits on its round face (the ribbon is on top, so the face is below the picture's centre), and where the "Demo"
    /// label starts beside the header ribbon.
    /// </summary>
    public static class LeaderboardRowLayout
    {
        /// <summary>Places with a medal: gold, silver and bronze.</summary>
        public const int MedalCount = 3;

        /// <summary>Whether <paramref name="rank"/> shows a medal instead of the plain number.</summary>
        public static bool HasMedal(int rank) => rank >= 1 && rank <= MedalCount;

        /// <summary>Horizontal centre of the rank (number or medal) in a row <paramref name="rowWidth"/> wide.</summary>
        public static float RankX(float rowWidth, float fraction) => -rowWidth / 2f + rowWidth * fraction;

        /// <summary>A medal's drawn height: a share of the row pitch.</summary>
        public static float MedalHeight(float rowPitch, float fraction) => rowPitch * fraction;

        /// <summary>
        /// Centre of the rank number on a medal centred at <paramref name="medalCenter"/>: <paramref name="faceCenterY"/>
        /// of the medal's height up from its bottom.
        /// </summary>
        public static Vector2 NumberCenter(Vector2 medalCenter, float medalHeight, float faceCenterY) =>
            medalCenter + new Vector2(0f, (faceCenterY - 0.5f) * medalHeight);

        /// <summary>Left edge of the "Demo" label: <paramref name="gap"/> right of a ribbon <paramref name="ribbonWidth"/> wide centred on x = 0.</summary>
        public static float DemoLeft(float ribbonWidth, float gap) => ribbonWidth / 2f + gap;
    }
}
