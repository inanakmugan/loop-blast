using LoopBlast.Simulation;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Editor-tunable home of the simulation configuration. The simulation never
    /// reads this asset directly; callers use <see cref="ToData"/>, which runs
    /// the SimConfigData validation every time the asset is used.
    /// </summary>
    [CreateAssetMenu(menuName = "Loop Blast/Sim Config", fileName = "SimConfig")]
    public sealed class SimConfig : ScriptableObject
    {
        [SerializeField] private int ticksPerSecond = SimConfigData.DefaultTicksPerSecond;
        [SerializeField] private double lapDurationSeconds = SimConfigData.DefaultLapDurationSeconds;
        [SerializeField] private double finaleSpeedMultiplier = SimConfigData.DefaultFinaleSpeedMultiplier;
        [SerializeField] private double parkDelaySeconds = SimConfigData.DefaultParkDelaySeconds;
        [SerializeField] private FinaleTriggerRule finaleTrigger = SimConfigData.DefaultFinaleTrigger;
        [SerializeField] private double cornerWeightCells = SimConfigData.DefaultCornerWeightCells;
        [SerializeField] private double gateWeightCells = SimConfigData.DefaultGateWeightCells;
        [SerializeField] private int trayGapUnits = SimConfigData.DefaultTrayGapUnits;
        [SerializeField] private double stallCheckLaps = SimConfigData.DefaultStallCheckLaps;
        [SerializeField] private double keyFlightSeconds = SimConfigData.DefaultKeyFlightSeconds;
        [SerializeField] private double hammerFlightSeconds = SimConfigData.DefaultHammerFlightSeconds;

        [Tooltip("Booster counts every level starts with until the meta phase (D34). Runtime only; not part of SimConfigData.")]
        [SerializeField] private DevBoosterCounts boosterCounts = new DevBoosterCounts();

        /// <summary>Default for <see cref="MaxStepsPerFrame"/> (D64): the value SimDriver used before Module 30.</summary>
        public const int DefaultMaxStepsPerFrame = 4;

        [Tooltip("Most simulation ticks one rendered frame runs; a longer frame drops the rest, so the game slows down instead of catching up (D64). Runtime only; not part of SimConfigData.")]
        [SerializeField] private int maxStepsPerFrame = DefaultMaxStepsPerFrame;

        /// <summary>Development booster counts (D34), reset on level start and restart.</summary>
        public DevBoosterCounts BoosterCounts => boosterCounts ?? new DevBoosterCounts();

        /// <summary>
        /// Most ticks the runtime runs per rendered frame (D64, Module 30); at least 1. Read by the driver only:
        /// the simulation's outcome depends on ticks, never on how many run in a frame.
        /// </summary>
        public int MaxStepsPerFrame => maxStepsPerFrame;

        /// <summary>
        /// Errors in the Runtime-only fields (<see cref="MaxStepsPerFrame"/> at least 1); empty when valid. The
        /// simulation fields are checked by <see cref="ToData"/>.
        /// </summary>
        public System.Collections.Generic.IReadOnlyList<string> Validate()
        {
            var errors = new System.Collections.Generic.List<string>();
            if (maxStepsPerFrame < 1)
            {
                errors.Add($"{nameof(maxStepsPerFrame)} must be at least 1 (is {maxStepsPerFrame}).");
            }

            return errors;
        }

        /// <summary>
        /// Builds the engine-free configuration the simulation consumes. Throws
        /// ArgumentOutOfRangeException if a serialized value is invalid.
        /// </summary>
        public SimConfigData ToData() => new SimConfigData(
            ticksPerSecond,
            lapDurationSeconds,
            finaleSpeedMultiplier,
            parkDelaySeconds,
            finaleTrigger,
            cornerWeightCells,
            gateWeightCells,
            trayGapUnits,
            stallCheckLaps,
            keyFlightSeconds,
            hammerFlightSeconds);
    }
}
