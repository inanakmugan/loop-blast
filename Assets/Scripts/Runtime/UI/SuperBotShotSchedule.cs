using System;
using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.UI
{
    /// <summary>
    /// One shot of the Super bot (Module 49): the Cube's Cell, when it fires (the bot is over the Cell's column on
    /// the pass that sweeps its row), when it lands (the Cube pops), its number in path order and its pass.
    /// </summary>
    public readonly struct SuperBotShot
    {
        /// <summary>Creates a shot.</summary>
        public SuperBotShot(Coord cell, float fireSeconds, float landSeconds, int number, int pass)
        {
            Cell = cell;
            FireSeconds = fireSeconds;
            LandSeconds = landSeconds;
            Number = number;
            Pass = pass;
        }

        /// <summary>The removed Cube's Cell.</summary>
        public Coord Cell { get; }

        /// <summary>Flight time at which the bot fires.</summary>
        public float FireSeconds { get; }

        /// <summary>Flight time at which the shot reaches the Cube and it pops.</summary>
        public float LandSeconds { get; }

        /// <summary>Position in path order, from 0; indexes the pitch steps.</summary>
        public int Number { get; }

        /// <summary>The pass that fires it.</summary>
        public int Pass { get; }
    }

    /// <summary>
    /// The Super bot's shots (Module 49, D84): one per removed Cube, fired when the bot passes over the Cube's
    /// column on the pass that sweeps its row, landing ShotSeconds later. Path order is by fire time, then the row
    /// nearest the bottom first, then the leftmost column, so the same Cells always give the same schedule. Every
    /// shot fires inside the sweep.
    /// </summary>
    public static class SuperBotShotSchedule
    {
        // Immutable: path order, a total order over distinct Cells.
        private static readonly Comparison<SuperBotShot> PathOrder = ComparePathOrder;

        /// <summary>
        /// Fills <paramref name="shots"/> (cleared first) with the shots of <paramref name="cells"/>, the Cells
        /// <paramref name="sweep"/> was planned for, numbered in path order.
        /// </summary>
        public static void Build(SuperBotSweep sweep, IReadOnlyList<Coord> cells, List<SuperBotShot> shots)
        {
            if (sweep == null || cells == null || shots == null)
            {
                throw new ArgumentNullException(sweep == null ? nameof(sweep) : cells == null ? nameof(cells) : nameof(shots));
            }

            shots.Clear();
            var shotSeconds = sweep.Timing.ShotSeconds;
            for (var i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                var pass = sweep.PassOfRow(cell.Y);
                if (pass < 0)
                {
                    throw new ArgumentException($"Cell {cell} was not in the Cells the sweep was planned for.", nameof(cells));
                }

                var fire = sweep.PassStart(pass) + sweep.PassSeconds * sweep.ColumnProgress(pass, cell.X);
                shots.Add(new SuperBotShot(cell, fire, fire + shotSeconds, 0, pass));
            }

            shots.Sort(PathOrder);
            for (var i = 0; i < shots.Count; i++)
            {
                var shot = shots[i];
                shots[i] = new SuperBotShot(shot.Cell, shot.FireSeconds, shot.LandSeconds, i, shot.Pass);
            }
        }

        private static int ComparePathOrder(SuperBotShot a, SuperBotShot b)
        {
            if (a.FireSeconds != b.FireSeconds)
            {
                return a.FireSeconds.CompareTo(b.FireSeconds);
            }

            if (a.Cell.Y != b.Cell.Y)
            {
                return b.Cell.Y.CompareTo(a.Cell.Y);
            }

            return a.Cell.X.CompareTo(b.Cell.X);
        }
    }
}
