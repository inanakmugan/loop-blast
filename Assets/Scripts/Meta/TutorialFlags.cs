using System;
using System.Collections.Generic;

namespace LoopBlast.Meta
{
    /// <summary>
    /// What the player has already been taught (Module 35, D69): forced tutorial
    /// steps finished per level, New Feature cards seen, booster intro cards seen,
    /// the once-only Slots-full step (Module 38 follow-up), and
    /// <see cref="SeenThroughLevel"/>, below which every step and card counts as
    /// seen. The last one carries the save migration from format 1 (levels already
    /// passed show nothing again) and the development level jump without the save
    /// having to know the tutorial data. Immutable; changes return new flags.
    /// </summary>
    public sealed class TutorialFlags
    {
        private readonly int[] stepLevels;
        private readonly int[] stepsDone;
        private readonly bool[] featureCardsSeen;
        private readonly bool[] boosterCardsSeen;

        /// <summary>
        /// Creates flags. <paramref name="stepLevels"/> and <paramref name="stepsDone"/> are parallel (level, finished
        /// steps); throws on different lengths, a level below 1, a level listed twice, a negative count, a booster array
        /// that is not <see cref="BoosterIds.Count"/> long or a negative <paramref name="seenThroughLevel"/>.
        /// <paramref name="isSlotsFullStepSeen"/> is the once-only Slots-full step's flag (false when absent).
        /// </summary>
        public TutorialFlags(IReadOnlyList<int> stepLevels, IReadOnlyList<int> stepsDone, IEnumerable<Feature> featureCardsSeen,
            IReadOnlyList<bool> boosterCardsSeen, int seenThroughLevel, bool isSlotsFullStepSeen = false)
        {
            IsSlotsFullStepFlagSet = isSlotsFullStepSeen;
            var levels = stepLevels ?? new int[0];
            var counts = stepsDone ?? new int[0];
            if (levels.Count != counts.Count)
            {
                throw new ArgumentException("Tutorial step levels and counts differ in length.", nameof(stepsDone));
            }

            this.stepLevels = new int[levels.Count];
            this.stepsDone = new int[counts.Count];
            for (var i = 0; i < levels.Count; i++)
            {
                if (levels[i] < 1)
                {
                    throw new ArgumentOutOfRangeException(nameof(stepLevels), levels[i], "A tutorial level must be at least 1.");
                }

                if (counts[i] < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(stepsDone), counts[i], $"Steps done on level {levels[i]} cannot be negative.");
                }

                for (var j = 0; j < i; j++)
                {
                    if (this.stepLevels[j] == levels[i])
                    {
                        throw new ArgumentException($"Tutorial level {levels[i]} is listed twice.", nameof(stepLevels));
                    }
                }

                this.stepLevels[i] = levels[i];
                this.stepsDone[i] = counts[i];
            }

            this.featureCardsSeen = new bool[Enum.GetValues(typeof(Feature)).Length];
            if (featureCardsSeen != null)
            {
                foreach (var feature in featureCardsSeen)
                {
                    var index = (int)feature;
                    if (index < 0 || index >= this.featureCardsSeen.Length)
                    {
                        throw new ArgumentOutOfRangeException(nameof(featureCardsSeen), feature, "Unknown feature.");
                    }

                    this.featureCardsSeen[index] = true;
                }
            }

            var boosters = boosterCardsSeen ?? new bool[BoosterIds.Count];
            if (boosters.Count != BoosterIds.Count)
            {
                throw new ArgumentException($"Expected {BoosterIds.Count} booster card flags.", nameof(boosterCardsSeen));
            }

            this.boosterCardsSeen = new bool[BoosterIds.Count];
            for (var i = 0; i < BoosterIds.Count; i++)
            {
                this.boosterCardsSeen[i] = boosters[i];
            }

            if (seenThroughLevel < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(seenThroughLevel), seenThroughLevel, "Seen-through level cannot be negative.");
            }

            SeenThroughLevel = seenThroughLevel;
        }

        /// <summary>A new player: nothing seen.</summary>
        public static readonly TutorialFlags None = new TutorialFlags(null, null, null, null, 0);

        /// <summary>Every step and card of a level at or below this one counts as seen and done.</summary>
        public int SeenThroughLevel { get; }

        /// <summary>Levels with saved step progress, parallel to <see cref="StepsDoneCounts"/>.</summary>
        public IReadOnlyList<int> StepLevels => stepLevels;

        /// <summary>Finished steps per entry of <see cref="StepLevels"/>.</summary>
        public IReadOnlyList<int> StepsDoneCounts => stepsDone;

        /// <summary>Feature cards seen, as flags indexed by <see cref="Feature"/>.</summary>
        public IReadOnlyList<bool> FeatureCardsSeen => featureCardsSeen;

        /// <summary>Booster cards seen, indexed by <see cref="BoosterId"/>.</summary>
        public IReadOnlyList<bool> BoosterCardsSeen => boosterCardsSeen;

        /// <summary>The features whose card was seen, in <see cref="Feature"/> order.</summary>
        public IReadOnlyList<Feature> SeenFeatures()
        {
            var list = new List<Feature>();
            for (var i = 0; i < featureCardsSeen.Length; i++)
            {
                if (featureCardsSeen[i])
                {
                    list.Add((Feature)i);
                }
            }

            return list;
        }

        /// <summary>Steps of <paramref name="level"/> finished (saved count only; see <see cref="IsLevelCovered"/>).</summary>
        public int StepsDone(int level)
        {
            for (var i = 0; i < stepLevels.Length; i++)
            {
                if (stepLevels[i] == level)
                {
                    return stepsDone[i];
                }
            }

            return 0;
        }

        /// <summary>Whether everything of <paramref name="level"/> counts as seen through <see cref="SeenThroughLevel"/>.</summary>
        public bool IsLevelCovered(int level) => level <= SeenThroughLevel;

        /// <summary>Whether the card of <paramref name="feature"/>, introduced at <paramref name="level"/>, was seen.</summary>
        public bool IsFeatureCardSeen(Feature feature, int level) => IsLevelCovered(level) || featureCardsSeen[(int)feature];

        /// <summary>Whether the intro card of <paramref name="booster"/>, introduced at <paramref name="level"/>, was seen.</summary>
        public bool IsBoosterCardSeen(BoosterId booster, int level) => IsLevelCovered(level) || boosterCardsSeen[(int)booster];

        /// <summary>The saved flag of the once-only Slots-full step alone (see <see cref="IsSlotsFullStepSeen"/>).</summary>
        public bool IsSlotsFullStepFlagSet { get; }

        /// <summary>
        /// Whether the once-only Slots-full step was seen (Module 38 follow-up): its flag is set, or
        /// <paramref name="level"/>, the level its lesson belongs to (the Slots tutorial's), is covered by
        /// <see cref="SeenThroughLevel"/>, the rule every other step and card follows.
        /// </summary>
        public bool IsSlotsFullStepSeen(int level) => IsLevelCovered(level) || IsSlotsFullStepFlagSet;

        /// <summary>Copy with the once-only Slots-full step seen.</summary>
        public TutorialFlags WithSlotsFullStepSeen() =>
            IsSlotsFullStepFlagSet ? this : new TutorialFlags(stepLevels, stepsDone, SeenFeatures(), boosterCardsSeen, SeenThroughLevel, true);

        /// <summary>Copy with <paramref name="count"/> steps of <paramref name="level"/> finished (a count never goes down).</summary>
        public TutorialFlags WithStepsDone(int level, int count)
        {
            if (level < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, "A tutorial level must be at least 1.");
            }

            if (count <= StepsDone(level))
            {
                return this;
            }

            var levels = new List<int>(stepLevels);
            var counts = new List<int>(stepsDone);
            var index = levels.IndexOf(level);
            if (index < 0)
            {
                levels.Add(level);
                counts.Add(count);
            }
            else
            {
                counts[index] = count;
            }

            return new TutorialFlags(levels, counts, SeenFeatures(), boosterCardsSeen, SeenThroughLevel, IsSlotsFullStepFlagSet);
        }

        /// <summary>Copy with the card of <paramref name="feature"/> seen.</summary>
        public TutorialFlags WithFeatureCardSeen(Feature feature)
        {
            if (featureCardsSeen[(int)feature])
            {
                return this;
            }

            var seen = new List<Feature>(SeenFeatures()) { feature };
            return new TutorialFlags(stepLevels, stepsDone, seen, boosterCardsSeen, SeenThroughLevel, IsSlotsFullStepFlagSet);
        }

        /// <summary>Copy with the intro card of <paramref name="booster"/> seen.</summary>
        public TutorialFlags WithBoosterCardSeen(BoosterId booster)
        {
            if (boosterCardsSeen[(int)booster])
            {
                return this;
            }

            var seen = (bool[])boosterCardsSeen.Clone();
            seen[(int)booster] = true;
            return new TutorialFlags(stepLevels, stepsDone, SeenFeatures(), seen, SeenThroughLevel, IsSlotsFullStepFlagSet);
        }

        /// <summary>Copy with another <see cref="SeenThroughLevel"/>; the individual flags stay.</summary>
        public TutorialFlags WithSeenThroughLevel(int level) =>
            level == SeenThroughLevel
                ? this
                : new TutorialFlags(stepLevels, stepsDone, SeenFeatures(), boosterCardsSeen, level, IsSlotsFullStepFlagSet);
    }
}
