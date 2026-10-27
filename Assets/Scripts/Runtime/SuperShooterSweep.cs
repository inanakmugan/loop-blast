using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The placeholder Super Shooter sweep: the simulation has already removed
    /// the Cubes and Board Elements; this only delays their disappearance on
    /// screen, left to right over <see cref="Layout.SuperSweepSeconds"/>. An
    /// element goes when the sweep reaches its left column. Plain C# so its
    /// timing can be tested; the caller hides each Cube and element it reports as due.
    /// </summary>
    public sealed class SuperShooterSweep
    {
        private readonly List<(Coord Cell, float Due)> pending = new List<(Coord, float)>();
        private readonly List<(int ElementId, float Due)> pendingElements = new List<(int, float)>();
        private int boardWidth;
        private float duration;
        private float elapsed;
        private bool isRunning;

        /// <summary>True from <see cref="Begin"/> until the sweep's time has passed and every Cube and element was reported.</summary>
        public bool IsActive => isRunning;

        /// <summary>
        /// Seconds after the start at which the Cube in column <paramref name="x"/>
        /// disappears: 0 for the left column, <paramref name="sweepSeconds"/> for
        /// the right one, linear in between.
        /// </summary>
        public static float Delay(int x, int width, float sweepSeconds) =>
            width <= 1 ? 0f : sweepSeconds * x / (width - 1f);

        /// <summary>Starts a sweep over a board <paramref name="width"/> columns wide; drops any unfinished one.</summary>
        public void Begin(int width, float sweepSeconds)
        {
            pending.Clear();
            pendingElements.Clear();
            boardWidth = width;
            duration = sweepSeconds;
            elapsed = 0f;
            isRunning = true;
        }

        /// <summary>Adds a Cube removed by this use.</summary>
        public void Add(Coord cell) => pending.Add((cell, Delay(cell.X, boardWidth, duration)));

        /// <summary>Adds an element removed by this use; <paramref name="leftColumn"/> is its leftmost column.</summary>
        public void AddElement(int elementId, int leftColumn) =>
            pendingElements.Add((elementId, Delay(leftColumn, boardWidth, duration)));

        /// <summary>
        /// Advances by <paramref name="deltaSeconds"/> and appends every Cube now
        /// due to <paramref name="due"/> and every element now due to <paramref name="dueElements"/>.
        /// </summary>
        public void Advance(float deltaSeconds, List<Coord> due, List<int> dueElements)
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

            for (var i = pendingElements.Count - 1; i >= 0; i--)
            {
                if (pendingElements[i].Due <= elapsed)
                {
                    dueElements.Add(pendingElements[i].ElementId);
                    pendingElements.RemoveAt(i);
                }
            }

            if (pending.Count == 0 && pendingElements.Count == 0 && elapsed >= duration)
            {
                isRunning = false;
            }
        }

        /// <summary>Stops at once without reporting the rest (restart).</summary>
        public void Clear()
        {
            pending.Clear();
            pendingElements.Clear();
            isRunning = false;
        }
    }
}
