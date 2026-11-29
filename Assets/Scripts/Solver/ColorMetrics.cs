using LoopBlast.Core;

namespace LoopBlast.Solver
{
    /// <summary>
    /// Static difficulty numbers for one Color, from the Board and Queue alone
    /// (ARCHITECTURE section 4, MECHANICS 13). Depths count only Cubes of other
    /// Colors, because a Shooter peels same-Color Cubes on later laps.
    /// </summary>
    public sealed class ColorMetrics
    {
        /// <summary>The Color.</summary>
        public ColorId Color { get; }

        /// <summary>Palette name, for reports.</summary>
        public string Name { get; }

        /// <summary>Cubes of this Color on the Board.</summary>
        public int CubeCount { get; }

        /// <summary>Total Queue Ammo of this Color; equals its Hit Demand on a valid level (I1, D21), which is <see cref="CubeCount"/> when it has no elements.</summary>
        public int AmmoTotal { get; }

        /// <summary>Queue Shooters of this Color, hidden ones included.</summary>
        public int ShooterCount { get; }

        /// <summary>
        /// Distinct Cells of this Color that are the first occupied Cell on at
        /// least one ray at level start. Element Cells count as Cells of the
        /// element's Color here and in every depth number below.
        /// </summary>
        public int ExposedAtStart { get; }

        /// <summary>Cells of this Color reachable through their own Color alone: per-cube depth 0.</summary>
        public int FreeCubes { get; }

        /// <summary>Fewest other-Color Cubes in front of any Cube of this Color, over every ray; 0 means exposed at start.</summary>
        public int LayerDepth { get; }

        /// <summary>The deepest Cube of this Color by its easiest side: max over Cubes of the per-cube depth.</summary>
        public int MaxLayerDepth { get; }

        /// <summary>Ammo of the first Shooter of this Color by Queue row, then column; 0 if none.</summary>
        public int FrontAmmo { get; }

        /// <summary>
        /// Ammo the front Shooter would still hold after clearing every Cube of
        /// its Color reachable through its own Color: max(0, FrontAmmo - free
        /// hits), where the free hits are <see cref="FreeCubes"/> with each Hard
        /// Pixel, Door or Snake that has a free Cell counted at its full hit
        /// count in place of its free Cells (Modules 29 and 38, D72). The
        /// remainder trap of MECHANICS 13.
        /// </summary>
        public int TrappedRemainder { get; }

        /// <summary>Smallest per-cube depth above 0 among Cubes of this Color; 0 when every Cube is free.</summary>
        public int TrappedDepth { get; }

        internal ColorMetrics(
            ColorId color,
            string name,
            int cubeCount,
            int ammoTotal,
            int shooterCount,
            int exposedAtStart,
            int freeCubes,
            int layerDepth,
            int maxLayerDepth,
            int frontAmmo,
            int trappedRemainder,
            int trappedDepth)
        {
            Color = color;
            Name = name;
            CubeCount = cubeCount;
            AmmoTotal = ammoTotal;
            ShooterCount = shooterCount;
            ExposedAtStart = exposedAtStart;
            FreeCubes = freeCubes;
            LayerDepth = layerDepth;
            MaxLayerDepth = maxLayerDepth;
            FrontAmmo = frontAmmo;
            TrappedRemainder = trappedRemainder;
            TrappedDepth = trappedDepth;
        }
    }
}
