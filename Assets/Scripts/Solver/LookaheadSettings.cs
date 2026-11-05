using System;
using System.Globalization;

namespace LoopBlast.Solver
{
    /// <summary>
    /// The tunables of <see cref="LookaheadPolicy"/>: how far it looks, how it
    /// scores what it sees, how much it may simulate, and how often it slips.
    /// Immutable; every number a run depends on lives here, so two policies
    /// with equal settings on the same level make the same taps.
    /// </summary>
    public sealed class LookaheadSettings
    {
        /// <summary>
        /// Default <see cref="HorizonLaps"/>: one lap shows a launch's own return,
        /// the next ones the Slot pressure it leaves behind; on the shipped levels
        /// four laps reach the Finale from most decisions, and 2, 4 and 8 all win
        /// every level (see the solver difficulty report).
        /// </summary>
        public const int DefaultHorizonLaps = 4;

        /// <summary>Default <see cref="RecheckTicks"/>: a quarter of a normal-speed lap.</summary>
        public const int DefaultRecheckTicks = 80;

        /// <summary>Default <see cref="MaxSimulatedTicks"/>: about half a minute of simulation per level on a desktop.</summary>
        public const long DefaultMaxSimulatedTicks = 3000000;

        /// <summary>Default <see cref="HitWeight"/>: one unit of Hit Demand removed.</summary>
        public const int DefaultHitWeight = 10;

        /// <summary>Default <see cref="OccupiedSlotWeight"/>: a held Slot costs three hits.</summary>
        public const int DefaultOccupiedSlotWeight = 30;

        /// <summary>Default <see cref="FullSlotsWeight"/>: Slots all taken is one return away from Out of space.</summary>
        public const int DefaultFullSlotsWeight = 60;

        /// <summary>Default <see cref="ParkedAmmoWeight"/>: Ammo brought back unspent.</summary>
        public const int DefaultParkedAmmoWeight = 1;

        /// <summary>Default <see cref="ExposureWeight"/>: one hittable Cell open on some ray.</summary>
        public const int DefaultExposureWeight = 2;

        /// <summary>The settings every report uses unless it says otherwise.</summary>
        public static LookaheadSettings Default { get; } = new LookaheadSettings();

        /// <summary>Horizon of each candidate's rollout, in laps at the level's normal speed.</summary>
        public int HorizonLaps { get; }

        /// <summary>After choosing to wait, the policy looks again after this many ticks even if nothing visible changed.</summary>
        public int RecheckTicks { get; }

        /// <summary>
        /// Cap on simulated ticks for one run (replays and rollouts). Once spent,
        /// the policy plays the rest as GreedyExposed; the cap is in ticks, not
        /// wall-clock time, so the run stays deterministic.
        /// </summary>
        public long MaxSimulatedTicks { get; }

        /// <summary>Score per hit made inside the horizon.</summary>
        public int HitWeight { get; }

        /// <summary>Penalty per occupied Slot at the end of the horizon.</summary>
        public int OccupiedSlotWeight { get; }

        /// <summary>Extra penalty when every Slot is occupied at the end of the horizon.</summary>
        public int FullSlotsWeight { get; }

        /// <summary>Penalty per unit of Ammo held by parked Shooters at the end of the horizon.</summary>
        public int ParkedAmmoWeight { get; }

        /// <summary>Score per distinct hittable Cell exposed at the end of the horizon.</summary>
        public int ExposureWeight { get; }

        /// <summary>Chance, 0..100, that a decision takes a random other option instead of the best (a player's mistake); 0 plays perfectly.</summary>
        public int SlipPercent { get; }

        /// <summary>Seed of the slip draws; unused when <see cref="SlipPercent"/> is 0.</summary>
        public int SlipSeed { get; }

        /// <summary>Creates settings; counts must be positive, weights and the slip chance in range.</summary>
        public LookaheadSettings(
            int horizonLaps = DefaultHorizonLaps,
            int recheckTicks = DefaultRecheckTicks,
            long maxSimulatedTicks = DefaultMaxSimulatedTicks,
            int hitWeight = DefaultHitWeight,
            int occupiedSlotWeight = DefaultOccupiedSlotWeight,
            int fullSlotsWeight = DefaultFullSlotsWeight,
            int parkedAmmoWeight = DefaultParkedAmmoWeight,
            int exposureWeight = DefaultExposureWeight,
            int slipPercent = 0,
            int slipSeed = 0)
        {
            RequirePositive(horizonLaps, nameof(horizonLaps));
            RequirePositive(recheckTicks, nameof(recheckTicks));
            if (maxSimulatedTicks <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxSimulatedTicks), maxSimulatedTicks, "Must be positive.");
            }

            RequireNotNegative(hitWeight, nameof(hitWeight));
            RequireNotNegative(occupiedSlotWeight, nameof(occupiedSlotWeight));
            RequireNotNegative(fullSlotsWeight, nameof(fullSlotsWeight));
            RequireNotNegative(parkedAmmoWeight, nameof(parkedAmmoWeight));
            RequireNotNegative(exposureWeight, nameof(exposureWeight));
            if (slipPercent < 0 || slipPercent > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(slipPercent), slipPercent, "Must be 0..100.");
            }

            HorizonLaps = horizonLaps;
            RecheckTicks = recheckTicks;
            MaxSimulatedTicks = maxSimulatedTicks;
            HitWeight = hitWeight;
            OccupiedSlotWeight = occupiedSlotWeight;
            FullSlotsWeight = fullSlotsWeight;
            ParkedAmmoWeight = parkedAmmoWeight;
            ExposureWeight = exposureWeight;
            SlipPercent = slipPercent;
            SlipSeed = slipSeed;
        }

        /// <summary>The same settings with a different slip chance and seed; used by the difficulty measure.</summary>
        public LookaheadSettings WithSlips(int slipPercent, int slipSeed) => new LookaheadSettings(
            HorizonLaps,
            RecheckTicks,
            MaxSimulatedTicks,
            HitWeight,
            OccupiedSlotWeight,
            FullSlotsWeight,
            ParkedAmmoWeight,
            ExposureWeight,
            slipPercent,
            slipSeed);

        /// <summary>Short form for policy names, e.g. "h2" or "h2 slip15@7".</summary>
        internal string Label => SlipPercent == 0
            ? string.Format(CultureInfo.InvariantCulture, "h{0}", HorizonLaps)
            : string.Format(CultureInfo.InvariantCulture, "h{0} slip{1}@{2}", HorizonLaps, SlipPercent, SlipSeed);

        private static void RequirePositive(int value, string name)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be positive.");
            }
        }

        private static void RequireNotNegative(int value, string name)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(name, value, "Must not be negative.");
            }
        }
    }
}
