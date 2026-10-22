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

        /// <summary>Default for <see cref="ParkDelaySeconds"/> (MEASURED).</summary>
        public const double DefaultParkDelaySeconds = 1.2;

        /// <summary>Default for <see cref="TrayCount"/>.</summary>
        public const int DefaultTrayCount = 5;

        /// <summary>Default for <see cref="SlotCount"/>.</summary>
        public const int DefaultSlotCount = 5;

        /// <summary>Default for <see cref="FinaleTrigger"/>.</summary>
        public const FinaleTriggerRule DefaultFinaleTrigger = FinaleTriggerRule.RemainingAtMostTrays;

        /// <summary>A shared instance holding the default values.</summary>
        public static SimConfigData Default { get; } = new SimConfigData(
            DefaultTicksPerSecond,
            DefaultLapDurationSeconds,
            DefaultFinaleSpeedMultiplier,
            DefaultParkDelaySeconds,
            DefaultTrayCount,
            DefaultSlotCount,
            DefaultFinaleTrigger);

        /// <summary>Fixed simulation steps per second. At least 1.</summary>
        public readonly int TicksPerSecond;

        /// <summary>Time for one full Lap at normal speed. Greater than 0.</summary>
        public readonly double LapDurationSeconds;

        /// <summary>Conveyor speed factor applied in Finale. At least 1.</summary>
        public readonly double FinaleSpeedMultiplier;

        /// <summary>Time from parking in a Slot until the Shooter can be relaunched. Greater than 0.</summary>
        public readonly double ParkDelaySeconds;

        /// <summary>Tray total used when a level does not override it. At least 1.</summary>
        public readonly int TrayCount;

        /// <summary>Slot count used when a level does not override it. At least 1.</summary>
        public readonly int SlotCount;

        /// <summary>Condition that starts Finale. Must be a defined rule.</summary>
        public readonly FinaleTriggerRule FinaleTrigger;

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
            FinaleTriggerRule finaleTrigger)
        {
            RequireCount(ticksPerSecond, nameof(ticksPerSecond), nameof(TicksPerSecond));
            RequireDuration(lapDurationSeconds, nameof(lapDurationSeconds), nameof(LapDurationSeconds));
            RequireMultiplier(finaleSpeedMultiplier, nameof(finaleSpeedMultiplier), nameof(FinaleSpeedMultiplier));
            RequireDuration(parkDelaySeconds, nameof(parkDelaySeconds), nameof(ParkDelaySeconds));
            RequireCount(trayCount, nameof(trayCount), nameof(TrayCount));
            RequireCount(slotCount, nameof(slotCount), nameof(SlotCount));
            if (!Enum.IsDefined(typeof(FinaleTriggerRule), finaleTrigger))
            {
                throw new ArgumentOutOfRangeException(nameof(finaleTrigger), finaleTrigger,
                    $"{nameof(FinaleTrigger)} must be a defined {nameof(FinaleTriggerRule)} value.");
            }

            TicksPerSecond = ticksPerSecond;
            LapDurationSeconds = lapDurationSeconds;
            FinaleSpeedMultiplier = finaleSpeedMultiplier;
            ParkDelaySeconds = parkDelaySeconds;
            TrayCount = trayCount;
            SlotCount = slotCount;
            FinaleTrigger = finaleTrigger;
        }

        // Written as "not greater than" so NaN is rejected too.
        private static void RequireDuration(double value, string paramName, string fieldName)
        {
            if (!(value > 0))
            {
                throw new ArgumentOutOfRangeException(paramName, value, $"{fieldName} must be greater than 0.");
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
