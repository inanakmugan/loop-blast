using System;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// The simulation's tunable values as plain, immutable, engine-free data.
    /// The constructor validates every value, so any instance the simulation
    /// receives is usable. Defaults are the MEASURED values from MECHANICS
    /// section 11, exposed as constants so every configuration source
    /// (including the Runtime SimConfig asset) shares one copy.
    /// Times are in seconds; conversion to ticks belongs to the simulation.
    /// </summary>
    public sealed class SimConfigData
    {
        /// <summary>Default for <see cref="TicksPerSecond"/>.</summary>
        public const int DefaultTicksPerSecond = 60;

        /// <summary>Default for <see cref="LapDurationSeconds"/> (MEASURED, Level 1).</summary>
        public const double DefaultLapDurationSeconds = 5.5;

        /// <summary>Default for <see cref="FinaleSpeedMultiplier"/> (MEASURED).</summary>
        public const double DefaultFinaleSpeedMultiplier = 2.0;

        /// <summary>
        /// Default for <see cref="ParkDelaySeconds"/>: none. The owner verified in the
        /// reference that a Shooter landing in a Slot can be relaunched at once; the
        /// measured ~1.2 s was the landing animation, and a delay makes levels
        /// unwinnable under pressure.
        /// </summary>
        public const double DefaultParkDelaySeconds = 0;

        /// <summary>Default for <see cref="TrayCount"/>.</summary>
        public const int DefaultTrayCount = 5;

        /// <summary>Default for <see cref="SlotCount"/>.</summary>
        public const int DefaultSlotCount = 5;

        /// <summary>Default for <see cref="FinaleTrigger"/> (D19).</summary>
        public const FinaleTriggerRule DefaultFinaleTrigger = FinaleTriggerRule.RemainingAtMostSlots;

        /// <summary>Default for <see cref="CornerWeightCells"/>.</summary>
        public const double DefaultCornerWeightCells = 1.5;

        /// <summary>Default for <see cref="GateWeightCells"/>.</summary>
        public const double DefaultGateWeightCells = 1.0;

        /// <summary>
        /// Default for <see cref="TrayGapUnits"/>: the distance fifteen ticks cover at
        /// normal speed, so the drawn Trays of linked members (Module 21) keep a
        /// small visible gap on the firing edges of every shipped board, as in the
        /// reference; a tuning value, not a rule change.
        /// </summary>
        public const int DefaultTrayGapUnits = 15 * LapGeometry.UnitsPerTick;

        /// <summary>Default for <see cref="StallCheckLaps"/>.</summary>
        public const double DefaultStallCheckLaps = 1.0;

        /// <summary>Default for <see cref="KeyFlightSeconds"/> (D35): 30 ticks at 60 ticks per second.</summary>
        public const double DefaultKeyFlightSeconds = 0.5;

        /// <summary>Default for <see cref="HammerFlightSeconds"/> (D56): the same as the Key flight.</summary>
        public const double DefaultHammerFlightSeconds = DefaultKeyFlightSeconds;

        /// <summary>A shared instance holding the default values.</summary>
        public static SimConfigData Default { get; } = new SimConfigData(
            DefaultTicksPerSecond,
            DefaultLapDurationSeconds,
            DefaultFinaleSpeedMultiplier,
            DefaultParkDelaySeconds,
            DefaultTrayCount,
            DefaultSlotCount,
            DefaultFinaleTrigger,
            DefaultCornerWeightCells,
            DefaultGateWeightCells,
            DefaultTrayGapUnits,
            DefaultStallCheckLaps,
            DefaultKeyFlightSeconds,
            DefaultHammerFlightSeconds);

        /// <summary>Fixed simulation steps per second. At least 1.</summary>
        public readonly int TicksPerSecond;

        /// <summary>Time for one full Lap at normal speed. Greater than 0.</summary>
        public readonly double LapDurationSeconds;

        /// <summary>Conveyor speed factor applied in Finale. At least 1.</summary>
        public readonly double FinaleSpeedMultiplier;

        /// <summary>Time from parking in a Slot until the Shooter can be relaunched. At least 0 and finite; 0 means at once.</summary>
        public readonly double ParkDelaySeconds;

        /// <summary>Tray total used when a level does not override it. At least 1.</summary>
        public readonly int TrayCount;

        /// <summary>Slot count used when a level does not override it. At least 1.</summary>
        public readonly int SlotCount;

        /// <summary>Condition that starts Finale. Must be a defined rule.</summary>
        public readonly FinaleTriggerRule FinaleTrigger;

        /// <summary>Length of each of the four Conveyor corners on the lap, in board cells. At least 0, finite.</summary>
        public readonly double CornerWeightCells;

        /// <summary>Length of the gate stretch between the left edge and the bottom edge, in board cells. At least 0, finite.</summary>
        public readonly double GateWeightCells;

        /// <summary>
        /// Lap-unit distance between consecutive members of a linked group: one
        /// Tray length. Members ride as one rigid unit, so this gap holds at any
        /// speed from entry to park. At least 1; the simulation also requires a
        /// whole group to fit on one lap.
        /// </summary>
        public readonly int TrayGapUnits;

        /// <summary>Laps' worth of movement without a hit after which the stall detector runs (D15). Greater than 0.</summary>
        public readonly double StallCheckLaps;

        /// <summary>
        /// Time from a Key's release or pairing until its Lock opens (D35); the
        /// Shooter stays Locked while the Key flies. Greater than 0; the
        /// simulation rounds it to whole ticks, at least one.
        /// </summary>
        public readonly double KeyFlightSeconds;

        /// <summary>
        /// Time from a Hammer leaving the Queue until it lands on the Plank and
        /// lowers its count (D56). Greater than 0 and finite; the simulation
        /// rounds it to whole ticks, at least one.
        /// </summary>
        public readonly double HammerFlightSeconds;

        /// <summary>
        /// Creates a validated configuration. Throws
        /// <see cref="ArgumentOutOfRangeException"/> whose ParamName is the
        /// offending parameter and whose message names the field.
        /// </summary>
        public SimConfigData(
            int ticksPerSecond,
            double lapDurationSeconds,
            double finaleSpeedMultiplier,
            double parkDelaySeconds,
            int trayCount,
            int slotCount,
            FinaleTriggerRule finaleTrigger,
            double cornerWeightCells,
            double gateWeightCells,
            int trayGapUnits,
            double stallCheckLaps,
            double keyFlightSeconds = DefaultKeyFlightSeconds,
            double hammerFlightSeconds = DefaultHammerFlightSeconds)
        {
            RequireCount(ticksPerSecond, nameof(ticksPerSecond), nameof(TicksPerSecond));
            RequireDuration(lapDurationSeconds, nameof(lapDurationSeconds), nameof(LapDurationSeconds));
            RequireMultiplier(finaleSpeedMultiplier, nameof(finaleSpeedMultiplier), nameof(FinaleSpeedMultiplier));
            RequireNonNegative(parkDelaySeconds, nameof(parkDelaySeconds), nameof(ParkDelaySeconds));
            RequireCount(trayCount, nameof(trayCount), nameof(TrayCount));
            RequireCount(slotCount, nameof(slotCount), nameof(SlotCount));
            if (!Enum.IsDefined(typeof(FinaleTriggerRule), finaleTrigger))
            {
                throw new ArgumentOutOfRangeException(nameof(finaleTrigger), finaleTrigger,
                    $"{nameof(FinaleTrigger)} must be a defined {nameof(FinaleTriggerRule)} value.");
            }

            RequireNonNegative(cornerWeightCells, nameof(cornerWeightCells), nameof(CornerWeightCells));
            RequireNonNegative(gateWeightCells, nameof(gateWeightCells), nameof(GateWeightCells));
            RequireCount(trayGapUnits, nameof(trayGapUnits), nameof(TrayGapUnits));
            RequireDuration(stallCheckLaps, nameof(stallCheckLaps), nameof(StallCheckLaps));
            RequireDuration(keyFlightSeconds, nameof(keyFlightSeconds), nameof(KeyFlightSeconds));
            if (double.IsInfinity(keyFlightSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(keyFlightSeconds), keyFlightSeconds, $"{nameof(KeyFlightSeconds)} must be finite.");
            }

            RequireDuration(hammerFlightSeconds, nameof(hammerFlightSeconds), nameof(HammerFlightSeconds));
            if (double.IsInfinity(hammerFlightSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(hammerFlightSeconds), hammerFlightSeconds, $"{nameof(HammerFlightSeconds)} must be finite.");
            }

            TicksPerSecond = ticksPerSecond;
            LapDurationSeconds = lapDurationSeconds;
            FinaleSpeedMultiplier = finaleSpeedMultiplier;
            ParkDelaySeconds = parkDelaySeconds;
            TrayCount = trayCount;
            SlotCount = slotCount;
            FinaleTrigger = finaleTrigger;
            CornerWeightCells = cornerWeightCells;
            GateWeightCells = gateWeightCells;
            TrayGapUnits = trayGapUnits;
            StallCheckLaps = stallCheckLaps;
            KeyFlightSeconds = keyFlightSeconds;
            HammerFlightSeconds = hammerFlightSeconds;
        }

        // Written as "not greater than" so NaN is rejected too.
        private static void RequireDuration(double value, string paramName, string fieldName)
        {
            if (!(value > 0))
            {
                throw new ArgumentOutOfRangeException(paramName, value, $"{fieldName} must be greater than 0.");
            }
        }

        // Written as "not at least" so NaN is rejected too. Infinity is rejected
        // because it cannot be converted to integer lap units.
        private static void RequireNonNegative(double value, string paramName, string fieldName)
        {
            if (!(value >= 0) || double.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(paramName, value, $"{fieldName} must be at least 0 and finite.");
            }
        }

        private static void RequireMultiplier(double value, string paramName, string fieldName)
        {
            if (!(value >= 1))
            {
                throw new ArgumentOutOfRangeException(paramName, value, $"{fieldName} must be at least 1.");
            }
        }

        private static void RequireCount(int value, string paramName, string fieldName)
        {
            if (value < 1)
            {
                throw new ArgumentOutOfRangeException(paramName, value, $"{fieldName} must be at least 1.");
            }
        }
    }
}
