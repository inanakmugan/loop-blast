namespace LoopBlast.UI
{
    /// <summary>
    /// The Super bot flight's numbers (Module 49, D84), copied from EffectsConfig by the view so the path and the
    /// shot schedule stay engine-free. Times are in seconds of flight time; sizes named Cells are in board Cells.
    /// </summary>
    public readonly struct SuperBotTiming
    {
        /// <summary>Creates the timing; the view passes EffectsConfig's validated values.</summary>
        public SuperBotTiming(
            float launchSeconds, float sweepSeconds, float exitSeconds, float turnSeconds, float maxTurnShare, int maxPasses,
            float shotSeconds, float heightCells, float turnBulgeCells, float exitDriftCells, float tiltDegrees, float squash)
        {
            LaunchSeconds = launchSeconds;
            SweepSeconds = sweepSeconds;
            ExitSeconds = exitSeconds;
            TurnSeconds = turnSeconds;
            MaxTurnShare = maxTurnShare;
            MaxPasses = maxPasses;
            ShotSeconds = shotSeconds;
            HeightCells = heightCells;
            TurnBulgeCells = turnBulgeCells;
            ExitDriftCells = exitDriftCells;
            TiltDegrees = tiltDegrees;
            Squash = squash;
        }

        /// <summary>From the launcher to the start of the first pass.</summary>
        public float LaunchSeconds { get; }

        /// <summary>Every pass and turn together; fixed, so a large board does not lengthen the flight.</summary>
        public float SweepSeconds { get; }

        /// <summary>From the end of the last pass to above the top of the screen.</summary>
        public float ExitSeconds { get; }

        /// <summary>One turn between passes, before the share cap.</summary>
        public float TurnSeconds { get; }

        /// <summary>The largest share of the sweep all turns together may take (0..1, exclusive).</summary>
        public float MaxTurnShare { get; }

        /// <summary>The most passes; more rows than this are grouped into bands of neighbouring rows.</summary>
        public int MaxPasses { get; }

        /// <summary>How long a shot flies from the bot to its Cube.</summary>
        public float ShotSeconds { get; }

        /// <summary>How far above a pass row's centre the bot flies, in Cells.</summary>
        public float HeightCells { get; }

        /// <summary>How far past the board edge a turn bulges, in Cells.</summary>
        public float TurnBulgeCells { get; }

        /// <summary>How far the exit drifts sideways in the last pass's direction, in Cells.</summary>
        public float ExitDriftCells { get; }

        /// <summary>How far the bot leans toward the direction it moves, in degrees.</summary>
        public float TiltDegrees { get; }

        /// <summary>The peak stretch of the launch: the bot is (1 - Squash) wide and (1 + Squash) tall mid-rise.</summary>
        public float Squash { get; }

        /// <summary>The whole flight.</summary>
        public float TotalSeconds => LaunchSeconds + SweepSeconds + ExitSeconds;
    }

    /// <summary>
    /// Where the board and the flight's ends are in world units: the board's left edge and top edge, its Cell size,
    /// the launcher and the height above which the bot has left the screen. Cell (x, y), y 0 at the top, has its
    /// centre at (Left + (x + 0.5) CellSize, Top - (y + 0.5) CellSize).
    /// </summary>
    public readonly struct SuperBotFrame
    {
        /// <summary>Creates a frame.</summary>
        public SuperBotFrame(float left, float top, float cellSize, SuperBotPoint launcher, float exitY)
        {
            Left = left;
            Top = top;
            CellSize = cellSize;
            Launcher = launcher;
            ExitY = exitY;
        }

        /// <summary>The board's left edge.</summary>
        public float Left { get; }

        /// <summary>The board's top edge.</summary>
        public float Top { get; }

        /// <summary>One Cell's side.</summary>
        public float CellSize { get; }

        /// <summary>Where the bot appears: the bottom centre of the Conveyor plus the configured offset.</summary>
        public SuperBotPoint Launcher { get; }

        /// <summary>The height the exit ends at, above the visible top of the screen.</summary>
        public float ExitY { get; }

        /// <summary>The world centre of Cell (x, y).</summary>
        public SuperBotPoint CellCenter(int x, int y) => new SuperBotPoint(Left + (x + 0.5f) * CellSize, Top - (y + 0.5f) * CellSize);
    }
}
