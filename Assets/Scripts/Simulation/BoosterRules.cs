using LoopBlast.Core;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// Fixed rules of the booster inputs (MECHANICS 9, Module 09). Booster
    /// counts are not here: the runtime owns them and only sends an input when
    /// one is available.
    /// </summary>
    public static class BoosterRules
    {
        /// <summary>Highest Tray total Add Tray can reach; equal to the validator's level maximum.</summary>
        public const int MaxTrayCount = LevelValidator.MaxTrayCount;

        /// <summary>Fewest movable Queue entries for Shuffle to be accepted.</summary>
        public const int MinShuffleMovable = 2;

        /// <summary>Level-independent base of every Shuffle seed.</summary>
        public const int ShuffleSeedBase = 0x5EEDB1A5;

        /// <summary>
        /// The System.Random seed of a Shuffle applied at <paramref name="tick"/>
        /// after <paramref name="shufflesUsed"/> earlier accepted Shuffles. Pure
        /// integer arithmetic (no HashCode, which is randomised per process), so a
        /// replay of the same inputs gets the same seed.
        /// </summary>
        public static int ShuffleSeed(int tick, int shufflesUsed) =>
            unchecked((ShuffleSeedBase * 31 + tick) * 31 + shufflesUsed);
    }
}
