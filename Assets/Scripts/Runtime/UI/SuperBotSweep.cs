using System;
using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.UI
{
    /// <summary>
    /// The Super bot's path (Module 49, D84), a pure function of the Cubes the booster removed and the timing. The
    /// bot launches from the launcher on an eased arc, sweeps the rows that held the Color from the bottom up in a
    /// zigzag (even passes left to right across the whole board width, odd passes right to left, an eased turn
    /// bulging past the board edge between them) and leaves upward past the top of the screen. More rows than
    /// <see cref="SuperBotTiming.MaxPasses"/> are split, in order, into that many bands of near-equal size (the first
    /// bands take the extra rows), each flown at the middle of its rows. With no removed Cube the bot makes one pass
    /// over the middle row. The sweep always lasts SweepSeconds: turns take TurnSeconds each, capped so all of them
    /// take at most MaxTurnShare of the sweep, and the passes share the rest equally at constant speed. Reused from
    /// use to use; its buffers grow only for a taller board than before.
    /// </summary>
    public sealed class SuperBotSweep
    {
        private const float HalfCell = 0.5f;

        private readonly List<int> rows = new List<int>();
        private readonly List<float> passRows = new List<float>();
        private bool[] hasRow = new bool[0];
        private int[] passOfRow = new int[0];
        private SuperBotFrame frame;
        private SuperBotTiming timing;
        private int width;
        private int height;
        private float passSeconds;
        private float turnSeconds;

        /// <summary>Passes planned by the last <see cref="Plan"/>; at least 1 after a plan.</summary>
        public int PassCount => passRows.Count;

        /// <summary>Seconds of each pass.</summary>
        public float PassSeconds => passSeconds;

        /// <summary>Seconds of each turn after the share cap (0 with one pass).</summary>
        public float TurnSeconds => turnSeconds;

        /// <summary>Flight time at which the first pass starts.</summary>
        public float SweepStart => timing.LaunchSeconds;

        /// <summary>Flight time at which the last pass ends and the exit starts.</summary>
        public float SweepEnd => timing.LaunchSeconds + timing.SweepSeconds;

        /// <summary>The whole flight.</summary>
        public float TotalSeconds => timing.TotalSeconds;

        /// <summary>The board width of the last plan, in Cells.</summary>
        public int BoardWidth => width;

        /// <summary>The timing of the last plan.</summary>
        public SuperBotTiming Timing => timing;

        /// <summary>The frame of the last plan.</summary>
        public SuperBotFrame Frame => frame;

        /// <summary>
        /// Plans a flight over a board <paramref name="boardWidth"/> x <paramref name="boardHeight"/> Cells for the
        /// removed <paramref name="cells"/>. Throws for an empty board, no allowed pass or a Cell outside the board.
        /// </summary>
        public void Plan(IReadOnlyList<Coord> cells, int boardWidth, int boardHeight, in SuperBotFrame flightFrame, in SuperBotTiming flightTiming)
        {
            if (cells == null)
            {
                throw new ArgumentNullException(nameof(cells));
            }

            if (boardWidth < 1 || boardHeight < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(boardWidth), $"The board must have at least one Cell ({boardWidth} x {boardHeight}).");
            }

            if (flightTiming.MaxPasses < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(flightTiming), flightTiming.MaxPasses, "At least one pass is needed.");
            }

            frame = flightFrame;
            timing = flightTiming;
            width = boardWidth;
            height = boardHeight;
            if (hasRow.Length < boardHeight)
            {
                hasRow = new bool[boardHeight];
                passOfRow = new int[boardHeight];
            }

            for (var y = 0; y < boardHeight; y++)
            {
                hasRow[y] = false;
                passOfRow[y] = -1;
            }

            for (var i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                if (cell.X < 0 || cell.Y < 0 || cell.X >= boardWidth || cell.Y >= boardHeight)
                {
                    throw new ArgumentException($"Cell {cell} lies outside the {boardWidth} x {boardHeight} board.", nameof(cells));
                }

                hasRow[cell.Y] = true;
            }

            // Bottom first: y grows downward.
            rows.Clear();
            for (var y = boardHeight - 1; y >= 0; y--)
            {
                if (hasRow[y])
                {
                    rows.Add(y);
                }
            }

            passRows.Clear();
            if (rows.Count == 0)
            {
                passRows.Add((boardHeight - 1) * HalfCell);
            }
            else
            {
                var passes = Math.Min(rows.Count, flightTiming.MaxPasses);
                var bandSize = rows.Count / passes;
                var extra = rows.Count % passes;
                var index = 0;
                for (var pass = 0; pass < passes; pass++)
                {
                    var size = bandSize + (pass < extra ? 1 : 0);
                    for (var k = index; k < index + size; k++)
                    {
                        passOfRow[rows[k]] = pass;
                    }

                    passRows.Add((rows[index] + rows[index + size - 1]) * HalfCell);
                    index += size;
                }
            }

            var turns = passRows.Count - 1;
            turnSeconds = turns == 0 ? 0f : Math.Min(flightTiming.TurnSeconds, flightTiming.SweepSeconds * flightTiming.MaxTurnShare / turns);
            passSeconds = (flightTiming.SweepSeconds - turns * turnSeconds) / passRows.Count;
        }

        /// <summary>The board row (a band's middle may lie between rows) pass <paramref name="pass"/> flies over.</summary>
        public float PassRow(int pass) => passRows[pass];

        /// <summary>True when pass <paramref name="pass"/> flies left to right.</summary>
        public static bool IsRightward(int pass) => pass % 2 == 0;

        /// <summary>The flight time at which pass <paramref name="pass"/> starts.</summary>
        public float PassStart(int pass) => timing.LaunchSeconds + pass * (passSeconds + turnSeconds);

        /// <summary>The pass that shoots the Cubes of row <paramref name="y"/>, or -1 when the row held none.</summary>
        public int PassOfRow(int y) => y >= 0 && y < height ? passOfRow[y] : -1;

        /// <summary>The share of pass <paramref name="pass"/> flown when the bot is over the centre of column <paramref name="x"/>.</summary>
        public float ColumnProgress(int pass, int x)
        {
            var fraction = (x + HalfCell) / width;
            return IsRightward(pass) ? fraction : 1f - fraction;
        }

        /// <summary>Where the bot is <paramref name="progress"/> (0..1) of the way along pass <paramref name="pass"/>.</summary>
        public SuperBotPoint PassPoint(int pass, float progress)
        {
            var across = IsRightward(pass) ? progress : 1f - progress;
            return new SuperBotPoint(frame.Left + across * width * frame.CellSize, PassY(pass));
        }

        /// <summary>The bot's pose <paramref name="seconds"/> after the flight started (held at the ends outside it).</summary>
        public SuperBotPose Pose(float seconds)
        {
            if (seconds < timing.LaunchSeconds)
            {
                return LaunchPose(Math.Max(0f, seconds) / timing.LaunchSeconds);
            }

            if (seconds < SweepEnd)
            {
                var local = seconds - timing.LaunchSeconds;
                var cycle = passSeconds + turnSeconds;
                var last = passRows.Count - 1;
                var pass = Math.Min((int)(local / cycle), last);
                var within = local - pass * cycle;
                if (pass == last || within < passSeconds)
                {
                    var progress = Clamp01(within / passSeconds);
                    return new SuperBotPose(PassPoint(pass, progress), PassTilt(pass), 1f, 1f);
                }

                return TurnPose(pass, Clamp01((within - passSeconds) / turnSeconds));
            }

            return ExitPose(Clamp01((seconds - SweepEnd) / timing.ExitSeconds));
        }

        /// <summary>The pitch of shot <paramref name="shotNumber"/>: the fixed steps in order, repeating.</summary>
        public static float PitchAt(IReadOnlyList<float> steps, int shotNumber)
        {
            if (steps == null || steps.Count == 0)
            {
                throw new ArgumentException("At least one pitch step is needed.", nameof(steps));
            }

            var index = shotNumber % steps.Count;
            return steps[index < 0 ? index + steps.Count : index];
        }

        // An eased rise: a quadratic curve whose control point is straight above the launcher at the first pass's
        // height, so the bot leaves upward and curves into the pass; it stretches tall mid-rise.
        private SuperBotPose LaunchPose(float s)
        {
            var eased = Smooth(s);
            var start = frame.Launcher;
            var end = PassPoint(0, 0f);
            var control = new SuperBotPoint(start.X, end.Y);
            var a = 1f - eased;
            var position = new SuperBotPoint(
                a * a * start.X + 2f * a * eased * control.X + eased * eased * end.X,
                a * a * start.Y + 2f * a * eased * control.Y + eased * eased * end.Y);
            var stretch = timing.Squash * (float)Math.Sin(Math.PI * s);
            return new SuperBotPose(position, PassTilt(0) * eased, 1f - stretch, 1f + stretch);
        }

        // From the end of pass k to the start of pass k + 1 at the same board edge, bulging outward past it.
        private SuperBotPose TurnPose(int pass, float s)
        {
            var eased = Smooth(s);
            var edge = PassPoint(pass, 1f);
            var outward = IsRightward(pass) ? 1f : -1f;
            var bulge = outward * timing.TurnBulgeCells * frame.CellSize * (float)Math.Sin(Math.PI * s);
            var y = edge.Y + (PassY(pass + 1) - edge.Y) * eased;
            var tilt = PassTilt(pass) + (PassTilt(pass + 1) - PassTilt(pass)) * eased;
            return new SuperBotPose(new SuperBotPoint(edge.X + bulge, y), tilt, 1f, 1f);
        }

        // Accelerating up from the last pass's end to above the screen, drifting on in that pass's direction.
        private SuperBotPose ExitPose(float s)
        {
            var last = passRows.Count - 1;
            var start = PassPoint(last, 1f);
            var drift = (IsRightward(last) ? 1f : -1f) * timing.ExitDriftCells * frame.CellSize;
            var end = new SuperBotPoint(start.X + drift, frame.ExitY);
            return new SuperBotPose(SuperBotPoint.Lerp(start, end, s * s), PassTilt(last) * (1f - s), 1f, 1f);
        }

        private float PassY(int pass) => frame.Top - (passRows[pass] + HalfCell) * frame.CellSize + timing.HeightCells * frame.CellSize;

        // Leaning into the motion: a bot moving right turns clockwise (negative degrees).
        private float PassTilt(int pass) => IsRightward(pass) ? -timing.TiltDegrees : timing.TiltDegrees;

        private static float Smooth(float s) => s * s * (3f - 2f * s);

        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
