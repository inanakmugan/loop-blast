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
        [SerializeField] private int traySpacingTicks = SimConfigData.DefaultTraySpacingTicks;
        [SerializeField] private double stallCheckLaps = SimConfigData.DefaultStallCheckLaps;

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
            traySpacingTicks,
            stallCheckLaps);
    }
}
