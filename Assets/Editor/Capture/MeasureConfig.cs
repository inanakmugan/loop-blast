using System.Collections.Generic;
using UnityEngine;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>
    /// The settings of Loop Blast > Dev > Measure Performance (Module 54) as an Editor-only asset. Two files can be
    /// compared only when they were made with the same values. The field initialisers are the defaults that Loop Blast >
    /// Config > Apply Measure Defaults restores.
    /// </summary>
    public sealed class MeasureConfig : ScriptableObject
    {
        /// <summary>Where the asset lives.</summary>
        public const string AssetPath = "Assets/Editor/Capture/MeasureConfig.asset";

        [SerializeField] private int countedRuns = 5;
        [SerializeField] private int leadInFrames = 60;
        [SerializeField] private int stillFrames = 300;
        [SerializeField] private int busyFrames = 600;
        [SerializeField] private int maxDiscardedRuns = 5;
        [SerializeField] private int largestLevelsPercent = 95;

        private const int MaxPercent = 100;

        /// <summary>Runs of each situation that count; one more is played before them and not counted.</summary>
        public int CountedRuns => countedRuns;

        /// <summary>Frames played before the first counted one, so that what is done once is over and the Trays are taken.</summary>
        public int LeadInFrames => leadInFrames;

        /// <summary>Frames counted in a run that stands still.</summary>
        public int StillFrames => stillFrames;

        /// <summary>
        /// Frames counted in a run with the Trays kept busy, one simulation tick each. With the lead-in it must end
        /// before the level does: the autoplay wins level 50 at tick 3618.
        /// </summary>
        public int BusyFrames => busyFrames;

        /// <summary>How many runs of one situation may be thrown away because the Game view lost focus.</summary>
        public int MaxDiscardedRuns => maxDiscardedRuns;

        /// <summary>The share of the largest Cube count a level needs to be a candidate (<see cref="BusiestLevel"/>).</summary>
        public int LargestLevelsPercent => largestLevelsPercent;

        /// <summary>Every invalid value, as text; empty when valid.</summary>
        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            RequireAtLeast(errors, nameof(countedRuns), countedRuns, 1);
            RequireAtLeast(errors, nameof(leadInFrames), leadInFrames, 0);
            RequireAtLeast(errors, nameof(stillFrames), stillFrames, 1);
            RequireAtLeast(errors, nameof(busyFrames), busyFrames, 1);
            RequireAtLeast(errors, nameof(maxDiscardedRuns), maxDiscardedRuns, 0);
            RequireAtLeast(errors, nameof(largestLevelsPercent), largestLevelsPercent, 1);
            if (largestLevelsPercent > MaxPercent)
            {
                errors.Add($"{nameof(largestLevelsPercent)} must be at most {MaxPercent} (is {largestLevelsPercent}).");
            }

            return errors;
        }

        private static void RequireAtLeast(List<string> errors, string field, int value, int least)
        {
            if (value < least)
            {
                errors.Add($"{field} must be {least} or above (is {value}).");
            }
        }
    }
}
