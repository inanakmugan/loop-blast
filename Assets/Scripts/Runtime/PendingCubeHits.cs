using LoopBlast.Core;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Projectiles still in flight per board Cell (D52). The simulation removes
    /// a Cube on the tick it is hit; the view keeps drawing it until the last
    /// projectile aimed at its Cell lands, a delay no longer than the flight.
    /// <see cref="IsCubeShown"/> is the one rule that decides what a Cell shows
    /// after a landing, a refill landing or a Super Shooter pop. Plain C# so it
    /// can be tested.
    /// </summary>
    public sealed class PendingCubeHits
    {
        private int[,] counts = new int[0, 0];

        /// <summary>
        /// True when a Cell's Cube is drawn: while a projectile is still flying to
        /// it (the Cube it will pop stays), or when the simulation holds a Cube
        /// there and no refill flight is still bringing it from its Pipe.
        /// </summary>
        public static bool IsCubeShown(int pendingHits, bool hasCube, bool isRefillFlying) =>
            pendingHits > 0 || (hasCube && !isRefillFlying);

        /// <summary>Sizes the counts for a board of <paramref name="width"/> x <paramref name="height"/>, all 0.</summary>
        public void Resize(int width, int height) => counts = new int[width, height];

        /// <summary>Projectiles in flight to <paramref name="cell"/>; 0 outside the board.</summary>
        public int Count(Coord cell) => IsInside(cell) ? counts[cell.X, cell.Y] : 0;

        /// <summary>A projectile left for <paramref name="cell"/>.</summary>
        public void Add(Coord cell)
        {
            if (IsInside(cell))
            {
                counts[cell.X, cell.Y]++;
            }
        }

        /// <summary>A projectile landed on <paramref name="cell"/>; returns how many are still flying there (never below 0).</summary>
        public int Land(Coord cell)
        {
            if (!IsInside(cell))
            {
                return 0;
            }

            if (counts[cell.X, cell.Y] > 0)
            {
                counts[cell.X, cell.Y]--;
            }

            return counts[cell.X, cell.Y];
        }

        /// <summary>Forgets every flight (restart).</summary>
        public void Clear() => System.Array.Clear(counts, 0, counts.Length);

        private bool IsInside(Coord cell) =>
            cell.X >= 0 && cell.Y >= 0 && cell.X < counts.GetLength(0) && cell.Y < counts.GetLength(1);
    }
}
