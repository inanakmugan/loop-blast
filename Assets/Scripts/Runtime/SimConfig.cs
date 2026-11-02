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
        [SerializeField] private int trayCount = SimConfigData.DefaultTrayCount;
        [SerializeField] private int slotCount = SimConfigData.DefaultSlotCount;
        [SerializeField] private FinaleTriggerRule finaleTrigger = SimConfigData.DefaultFinaleTrigger;
        [SerializeField] private double cornerWeightCells = SimConfigData.DefaultCornerWeightCells;
        [SerializeField] private double gateWeightCells = SimConfigData.DefaultGateWeightCells;
        [SerializeField] private int trayGapUnits = SimConfigData.DefaultTrayGapUnits;
        [SerializeField] private double stallCheckLaps = SimConfigData.DefaultStallCheckLaps;
        [SerializeField] private double keyFlightSeconds = SimConfigData.DefaultKeyFlightSeconds;
        [SerializeField] private double hammerFlightSeconds = SimConfigData.DefaultHammerFlightSeconds;

        [Tooltip("Booster counts every level starts with until the meta phase (D34). Runtime only; not part of SimConfigData.")]
        [SerializeField] private DevBoosterCounts boosterCounts = new DevBoosterCounts();

        /// <summary>Development booster counts (D34), reset on level start and restart.</summary>
        public DevBoosterCounts BoosterCounts => boosterCounts ?? new DevBoosterCounts();

        /// <summary>
        /// Builds the engine-free configuration the simulation consumes. Throws
        /// ArgumentOutOfRangeException if a serialized value is invalid.
        /// </summary>
        public SimConfigData ToData() => new SimConfigData(
            ticksPerSecond,
            lapDurationSeconds,
            finaleSpeedMultiplier,
            parkDelaySeconds,
            trayCount,
            slotCount,
            finaleTrigger,
            cornerWeightCells,
            gateWeightCells,
            trayGapUnits,
            stallCheckLaps,
            keyFlightSeconds,
            hammerFlightSeconds);
    }
}
