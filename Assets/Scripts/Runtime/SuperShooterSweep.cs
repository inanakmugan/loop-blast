using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The timing of the Super Shooter flyover (Module 22 pass 2): the
    /// simulation has already removed the Cubes; this only delays their pops on
    /// screen. The gold Bot flies from its launcher to the Board's left edge
    /// (approach), across the Board (flight, its x linear in time, see
    /// <see cref="SuperFlyover"/>), and out past the right edge (exit). A Cube
    /// pops when the Bot passes over its column, each row down the column a
    /// further row delay later. The only element it removes, the Color's live
    /// Pipe, is hidden by the caller when the flyover ends (D40). Plain C# so
    /// its timing can be tested; the caller pops each Cube it reports as due.
    /// </summary>
    public sealed class SuperShooterSweep
    {
        private readonly List<(Coord Cell, float Due)> pending = new List<(Coord, float)>();
        private int boardWidth;
        private float approach;
        private float flight;
        private float rowDelay;
        private float duration;
        private float elapsed;
        private bool isRunning;

        /// <summary>True from <see cref="Begin"/> until the flyover's time has passed and every Cube was reported.</summary>
        public bool IsActive => isRunning;

        /// <summary>Seconds since the flyover began.</summary>
        public float Elapsed => elapsed;

        /// <summary>Seconds until the flyover ends; 0 when it is not running.</summary>
        public float Remaining => isRunning ? System.Math.Max(0f, duration - elapsed) : 0f;

        /// <summary>
        /// Seconds after the start at which the Cube at column <paramref name="x"/>,
        /// row <paramref name="y"/> (0 at the top) of a board <paramref name="width"/>
        /// columns wide pops: when the Bot, crossing the Board in
        /// <paramref name="flightSeconds"/> after <paramref name="approachSeconds"/>,
        /// is over the column's centre, plus <paramref name="rowDelaySeconds"/> per row.
        /// </summary>
        public static float Delay(int x, int y, int width, float approachSeconds, float flightSeconds, float rowDelaySeconds) =>
            approachSeconds + (width <= 0 ? 0f : flightSeconds * (x + 0.5f) / width) + rowDelaySeconds * y;

        /// <summary>Starts a flyover over a board <paramref name="width"/> columns wide; drops any unfinished one.</summary>
        public void Begin(int width, float approachSeconds, float flightSeconds, float exitSeconds, float rowDelaySeconds)
        {
            pending.Clear();
            boardWidth = width;
            approach = approachSeconds;
            flight = flightSeconds;
            rowDelay = rowDelaySeconds;
            duration = approachSeconds + flightSeconds + exitSeconds;
            elapsed = 0f;
            isRunning = true;
        }

        /// <summary>Adds a Cube removed by this use.</summary>
        public void Add(Coord cell)
        {
            var due = Delay(cell.X, cell.Y, boardWidth, approach, flight, rowDelay);
            pending.Add((cell, due));
            if (due > duration)
            {
                // A tall column's last rows may pop after the Bot has left; the flyover lasts until they have.
                duration = due;
            }
        }

        /// <summary>Advances by <paramref name="deltaSeconds"/> and appends every Cube now due to <paramref name="due"/>.</summary>
        public void Advance(float deltaSeconds, List<Coord> due)
        {
            if (!isRunning)
            {
                return;
            }

            elapsed += deltaSeconds;
            for (var i = pending.Count - 1; i >= 0; i--)
            {
                if (pending[i].Due <= elapsed)
                {
                    due.Add(pending[i].Cell);
                    pending.RemoveAt(i);
                }
            }

            if (pending.Count == 0 && elapsed >= duration)
            {
                isRunning = false;
            }
        }

        /// <summary>Stops at once without reporting the rest (restart).</summary>
        public void Clear()
        {
            pending.Clear();
            isRunning = false;
        }
    }
}
