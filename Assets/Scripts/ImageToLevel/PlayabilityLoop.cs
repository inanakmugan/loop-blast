using System;
using System.Collections.Generic;
using System.Globalization;
using LoopBlast.Core;
using LoopBlast.Simulation;
using LoopBlast.Solver;

namespace LoopBlast.ImageToLevel
{
    /// <summary>How one entry of the loop ended.</summary>
    public enum TryOutcome
    {
        /// <summary>Playable and measured.</summary>
        Measured,

        /// <summary>The clean Lookahead run did not win with Hit Demand matching (D60 Playable gate); not measured.</summary>
        NotPlayable,

        /// <summary>The queue builder could not build the level.</summary>
        BuildFailed,

        /// <summary>The built level failed the validator.</summary>
        Invalid,

        /// <summary>The colour count was refused by a suitability check; no level was built.</summary>
        ColorCountRefused
    }

    /// <summary>The final answer of a conversion.</summary>
    public enum Verdict
    {
        /// <summary>The best try's difficulty is inside the tier's band.</summary>
        InBand,

        /// <summary>No try reached the band; the closest playable one is kept.</summary>
        Closest,

        /// <summary>Levels were built but none passed the Playable gate.</summary>
        NoPlayableTry,

        /// <summary>The image was refused (every colour count, or a colour-independent check).</summary>
        Refused
    }

    /// <summary>One entry of the loop's try list. Immutable.</summary>
    public sealed class LoopTry
    {
        /// <summary>Measured-try number counted against the try limit (1-based); 0 for a refused colour count.</summary>
        public int Number { get; }

        /// <summary>Colour count asked for.</summary>
        public int RequestedColors { get; }

        /// <summary>Colours on the Board after cleanup and rounding; 0 when refused.</summary>
        public int BoardColors { get; }

        /// <summary>Queue profile; null for a refused colour count.</summary>
        public QueueProfile? Profile { get; }

        /// <summary>Queue seed (0 for a refused colour count).</summary>
        public int Seed { get; }

        /// <summary>Shooters in the Queue (0 when not built).</summary>
        public int Shooters { get; }

        /// <summary>How the try ended.</summary>
        public TryOutcome Outcome { get; }

        /// <summary>Clean Lookahead outcome when the gate ran.</summary>
        public PlayOutcome? Clean { get; }

        /// <summary>Mistake-loss percent with the search seeds, when measured.</summary>
        public int? MistakeLossPercent { get; }

        /// <summary>Percentage points from the band (0 inside), when measured.</summary>
        public int? BandDistance { get; }

        /// <summary>Refusal, builder or validator text when there is one.</summary>
        public string Detail { get; }

        /// <summary>The built level, when one was built.</summary>
        public LevelData Level { get; }

        /// <summary>Slot count of the try (0 for a refused colour count).</summary>
        public int Slots { get; }

        /// <summary>Hidden Shooter percentage of the try.</summary>
        public int HiddenPercent { get; }

        /// <summary>Linked pairs of the try.</summary>
        public int Links { get; }

        /// <summary>Mistake-loss percent with the confirmation seeds; null when this try was not confirmed.</summary>
        public int? ConfirmedPercent { get; }

        /// <summary>Percentage points of <see cref="ConfirmedPercent"/> from the band (0 inside); null when not confirmed.</summary>
        public int? ConfirmedDistance { get; }

        /// <summary>This try with its confirmation measure.</summary>
        internal LoopTry WithConfirmation(int percent, int distance) => new LoopTry(
            Number, RequestedColors, BoardColors, Profile, Seed, Shooters, Outcome, Clean, MistakeLossPercent, BandDistance, Detail, Level,
            Slots, HiddenPercent, Links, percent, distance);

        internal LoopTry(int number, int requested, int boardColors, QueueProfile? profile, int seed, int shooters, TryOutcome outcome,
            PlayOutcome? clean, int? percent, int? distance, string detail, LevelData level, int slots = 0, int hiddenPercent = 0, int links = 0,
            int? confirmedPercent = null, int? confirmedDistance = null)
        {
            ConfirmedPercent = confirmedPercent;
            ConfirmedDistance = confirmedDistance;
            Slots = slots;
            HiddenPercent = hiddenPercent;
            Links = links;
            Number = number;
            RequestedColors = requested;
            BoardColors = boardColors;
            Profile = profile;
            Seed = seed;
            Shooters = shooters;
            Outcome = outcome;
            Clean = clean;
            MistakeLossPercent = percent;
            BandDistance = distance;
            Detail = detail;
            Level = level;
        }

        /// <summary>One line: "try 3: 6 colours (6 on Board), ManySmall seed 1, 26 Shooters, mistake loss 25%, distance 0".</summary>
        public string Line()
        {
            if (Outcome == TryOutcome.ColorCountRefused)
            {
                return Invariant($"{RequestedColors} colours refused: {Detail}");
            }

            var head = Invariant($"try {Number}: {RequestedColors} colours ({BoardColors} on Board), {Profile} seed {Seed}, {KnobText()}, {Shooters} Shooters, ");
            switch (Outcome)
            {
                case TryOutcome.Measured:
                    return head + Invariant($"mistake loss {MistakeLossPercent}%, {(BandDistance == 0 ? "in band" : BandDistance + " points from the band")}") +
                           (ConfirmedPercent.HasValue
                               ? Invariant($"; confirmed {ConfirmedPercent}%, {(ConfirmedDistance == 0 ? "in band" : ConfirmedDistance + " points from the band")}")
                               : string.Empty);
                case TryOutcome.NotPlayable:
                    return head + Invariant($"not playable (clean Lookahead {Clean})");
                case TryOutcome.Invalid:
                    return head + "invalid: " + Detail;
                default:
                    return head + "not built: " + Detail;
            }
        }

        /// <summary>"Slots 4", with ", hidden 10%" and ", 2 links" when they are not zero.</summary>
        public string KnobText() =>
            Invariant($"Slots {Slots}") + (HiddenPercent > 0 ? Invariant($", hidden {HiddenPercent}%") : string.Empty) + (Links > 0 ? Invariant($", {Links} links") : string.Empty);

        private static string Invariant(FormattableString text) => FormattableString.Invariant(text);
    }

    /// <summary>Everything one conversion produced, for the panel and the report. Immutable.</summary>
    public sealed class ConversionResult
    {
        /// <summary>Source file name.</summary>
        public string FileName { get; }

        /// <summary>Level id.</summary>
        public string Id { get; }

        /// <summary>Level name.</summary>
        public string Name { get; }

        /// <summary>The options it ran with.</summary>
        public ConversionOptions Options { get; }

        /// <summary>Steps 1 to 3.</summary>
        public PreparedImage Prepared { get; }

        /// <summary>Steps 4 to 7 per colour count, in the order tried.</summary>
        public IReadOnlyList<ColorCountResult> ColorResults { get; }

        /// <summary>Every entry of the loop.</summary>
        public IReadOnlyList<LoopTry> Tries { get; }

        /// <summary>The kept try (closest to the band, first on a tie); null when none was measured.</summary>
        public LoopTry Best { get; }

        /// <summary>The steps 4 to 7 result of <see cref="Best"/>.</summary>
        public ColorCountResult BestColors { get; }

        /// <summary>Mistake-loss percent of the best try with the confirmation seeds; null when not confirmed.</summary>
        public int? ConfirmedPercent { get; }

        /// <summary>The verdict, on the confirmed number when there is one.</summary>
        public Verdict Verdict { get; }

        /// <summary>True when the owner cancelled the search.</summary>
        public bool Cancelled { get; }

        /// <summary>Tier band low end, percent.</summary>
        public int BandMin { get; }

        /// <summary>Tier band high end, percent.</summary>
        public int BandMax { get; }

        /// <summary>Tray count used.</summary>
        public int TrayCount { get; }

        /// <summary>Slot count of the best try; the tier's count when there is none.</summary>
        public int SlotCount { get; }

        /// <summary>Search seeds per measure.</summary>
        public int MeasureSeeds { get; }

        /// <summary>Confirmation seeds (0 when skipped).</summary>
        public int ConfirmSeeds { get; }

        /// <summary>The level to open as a draft or save; null when refused or nothing was playable.</summary>
        public LevelData Level => Best?.Level;

        /// <summary>The Board to show: the best try's, else the last colour count that built one; null when every count was refused.</summary>
        public CubeBoard PreviewBoard
        {
            get
            {
                if (BestColors?.Board != null)
                {
                    return BestColors.Board;
                }

                for (var i = ColorResults.Count - 1; i >= 0; i--)
                {
                    if (ColorResults[i].Board != null)
                    {
                        return ColorResults[i].Board;
                    }
                }

                return null;
            }
        }

        /// <summary>The verdict's difficulty number: the confirmed percent, else the search percent.</summary>
        public int? VerdictPercent => ConfirmedPercent ?? Best?.MistakeLossPercent;

        internal ConversionResult(string fileName, string id, string name, ConversionOptions options, PreparedImage prepared,
            List<ColorCountResult> colorResults, List<LoopTry> tries, LoopTry best, ColorCountResult bestColors, int? confirmed,
            Verdict verdict, bool cancelled, ImageToLevelSettings settings)
        {
            FileName = fileName;
            Id = id;
            Name = name;
            Options = options;
            Prepared = prepared;
            ColorResults = colorResults.AsReadOnly();
            Tries = tries.AsReadOnly();
            Best = best;
            BestColors = bestColors;
            ConfirmedPercent = confirmed;
            Verdict = verdict;
            Cancelled = cancelled;
            BandMin = settings.BandMin(options.Tier);
            BandMax = settings.BandMax(options.Tier);
            TrayCount = settings.TrayCount(options.Tier);
            SlotCount = best != null ? best.Slots : settings.SlotCount(options.Tier);
            MeasureSeeds = settings.MeasureSeeds;
            ConfirmSeeds = settings.ConfirmSeeds;
        }

        /// <summary>Every refusing check of the image and of each colour count, one per line.</summary>
        public IReadOnlyList<string> RefusalLines()
        {
            var lines = new List<string>();
            foreach (var check in Prepared.Checks)
            {
                if (!check.Passed && !check.IsWarning)
                {
                    lines.Add(check.Line());
                }
            }

            foreach (var colors in ColorResults)
            {
                foreach (var check in colors.Checks)
                {
                    if (!check.Passed && !check.IsWarning)
                    {
                        lines.Add(colors.RequestedColors.ToString(CultureInfo.InvariantCulture) + " colours: " + check.Line());
                    }
                }
            }

            return lines.AsReadOnly();
        }

        /// <summary>Raised warnings (the image's and the best colour count's), one per line.</summary>
        public IReadOnlyList<string> WarningLines()
        {
            var lines = new List<string>();
            foreach (var check in Prepared.Checks)
            {
                if (check.IsWarning && !check.Passed)
                {
                    lines.Add(check.Line());
                }
            }

            return lines.AsReadOnly();
        }
    }

    /// <summary>
    /// The playability loop (D68). A stepper: each <see cref="Step"/> runs one
    /// entry, so the Editor can show a cancelable progress bar between tries
    /// without threads. Fixed order: colour count from the range maximum down
    /// to the minimum (steps 3 to 7 rerun per count; a refused count is
    /// recorded and costs no try); per count the difficulty ladder (Slot count
    /// from the tier's down to the minimum, then the hidden percentage steps,
    /// then the linked pair steps, each knob staying at its last value); per
    /// rung the profiles Mixed, ManySmall, FewLarge; per profile seeds
    /// QueueSeedStart onwards. The ladder only gets harder, so when no try of a
    /// rung measured below the band the harder rungs are skipped and the next
    /// colour count starts. Each try builds the level, applies the Playable
    /// gate (clean Lookahead wins with Hit Demand matching, D60) and measures
    /// the mistake-loss rate with the search seeds. A try that lands in the
    /// band is measured again at once with the confirmation seeds: inside the
    /// band the loop ends; outside it the search goes on from where it was,
    /// within the try limit. If no try was ever confirmed, the closest one is
    /// confirmed at the end. The verdict always stands on the confirmation
    /// seeds, and the kept try is the confirmed one closest to the band.
    /// Deterministic.
    /// </summary>
    public sealed class PlayabilityLoop
    {
        /// <summary>The order in which profiles are tried for each colour count.</summary>
        public static readonly IReadOnlyList<QueueProfile> ProfileOrder =
            Array.AsReadOnly(new[] { QueueProfile.Mixed, QueueProfile.ManySmall, QueueProfile.FewLarge });

        private readonly string fileName;
        private readonly string id;
        private readonly string name;
        private readonly ConversionOptions options;
        private readonly ImageToLevelSettings settings;
        private readonly IReadOnlyList<NamedColor> master;
        private readonly IQueueBuilder builder;
        private readonly SimConfigData config;
        private readonly PreparedImage prepared;
        private readonly List<ColorCountResult> colorResults = new List<ColorCountResult>();
        private readonly List<LoopTry> tries = new List<LoopTry>();
        private readonly List<(int Slots, int Hidden, int Links)> ladder = new List<(int, int, int)>();

        // Mistake-loss percent of a level with a number of slip seeds: the Lookahead difficulty measure unless a caller
        // (a test) supplies its own.
        private readonly Func<LevelData, int, int> measure;
        private int colorCount;
        private ColorCountResult current;
        private int rungIndex;
        private bool rungHadEasyTry;
        private int profileIndex;
        private int seedIndex;
        private int measured;

        // The colour-count result each entry of `tries` was built from (null for a refused colour count).
        private readonly List<ColorCountResult> tryColors = new List<ColorCountResult>();

        // Index in `tries` of the try the next step confirms with the confirmation seeds; -1 when none is waiting.
        private int pendingConfirm = -1;
        private bool searchDone;
        private bool cancelled;
        private bool finished;

        /// <summary>
        /// Prepares the image (steps 1 and 2); throws for invalid settings or options.
        /// <paramref name="measure"/> (level, slip seeds) gives the mistake-loss percent;
        /// leave it null for the Lookahead difficulty measure (tests pass their own).
        /// </summary>
        public PlayabilityLoop(
            RgbaImage image,
            string fileName,
            ConversionOptions options,
            ImageToLevelSettings settings,
            IReadOnlyList<NamedColor> master,
            IQueueBuilder builder,
            SimConfigData config,
            Func<LevelData, int, int> measure = null)
        {
            this.measure = measure ?? ((level, seeds) => DifficultyMeasure.Measure(level, config, new DifficultySettings(slipRuns: seeds)).MistakeLossPercent);
            this.fileName = fileName ?? throw new ArgumentNullException(nameof(fileName));
            this.options = options ?? throw new ArgumentNullException(nameof(options));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.master = master ?? Array.Empty<NamedColor>();
            this.builder = builder ?? throw new ArgumentNullException(nameof(builder));
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            id = LevelAssembly.LevelId(fileName);
            name = LevelAssembly.LevelName(fileName);
            prepared = ImagePipeline.Prepare(image, options, settings);
            colorCount = options.ColorMax;

            // The difficulty ladder, easiest rung first; each knob keeps its last value while the next one steps.
            var slots = settings.SlotCount(options.Tier);
            var lowest = Math.Min(slots, settings.MinSlotCount);
            var hidden = settings.HiddenPercentSteps[0];
            var links = settings.LinkCountSteps[0];
            for (var s = slots; s >= lowest; s--)
            {
                ladder.Add((s, hidden, links));
            }

            for (var i = 1; i < settings.HiddenPercentSteps.Count; i++)
            {
                hidden = settings.HiddenPercentSteps[i];
                ladder.Add((lowest, hidden, links));
            }

            for (var i = 1; i < settings.LinkCountSteps.Count; i++)
            {
                links = settings.LinkCountSteps[i];
                ladder.Add((lowest, hidden, links));
            }
            if (prepared.IsRefused)
            {
                searchDone = true;
                finished = true;
            }
        }

        /// <summary>True when nothing is left to run.</summary>
        public bool IsFinished => finished;

        /// <summary>Measured tries so far.</summary>
        public int MeasuredTries => measured;

        /// <summary>The difficulty ladder: Slots, hidden percentage and linked pairs of each rung, easiest first.</summary>
        public IReadOnlyList<(int Slots, int Hidden, int Links)> Ladder => ladder.AsReadOnly();

        /// <summary>Upper bound of the steps still to run plus those run, for a progress bar.</summary>
        public int StepEstimate
        {
            get
            {
                var counts = options.ColorMax - options.ColorMin + 1;
                var all = Math.Min(settings.TryLimit, counts * ladder.Count * ProfileOrder.Count * settings.SeedsPerProfile);
                return Math.Max(1, all + (settings.ConfirmSeeds > 0 ? 1 : 0));
            }
        }

        /// <summary>Steps run so far (tries, refused counts and the confirmation).</summary>
        public int StepsDone { get; private set; }

        /// <summary>What the next <see cref="Step"/> will do, for the progress bar.</summary>
        public string NextLabel
        {
            get
            {
                if (finished)
                {
                    return "done";
                }

                if (pendingConfirm >= 0)
                {
                    return string.Format(CultureInfo.InvariantCulture, "confirming try {0} with {1} seeds", tries[pendingConfirm].Number, settings.ConfirmSeeds);
                }

                return string.Format(
                    CultureInfo.InvariantCulture, "try {0} of at most {1}: {2} colours, {3} seed {4}, Slots {5}, hidden {6}%, {7} links",
                    measured + 1, settings.TryLimit, colorCount, ProfileOrder[profileIndex], settings.QueueSeedStart + seedIndex,
                    ladder[rungIndex].Slots, ladder[rungIndex].Hidden, ladder[rungIndex].Links);
            }
        }

        /// <summary>Runs one entry; false once the loop is finished.</summary>
        public bool Step()
        {
            if (finished)
            {
                return false;
            }

            StepsDone++;
            if (pendingConfirm >= 0)
            {
                ConfirmPending();
                return Continue();
            }

            if (searchDone)
            {
                return Continue();
            }

            if (current == null)
            {
                current = ImagePipeline.ForColorCount(prepared, colorCount, options, master, settings);
                colorResults.Add(current);
                if (current.IsRefused)
                {
                    tryColors.Add(null);
                    tries.Add(new LoopTry(0, colorCount, 0, null, 0, 0, TryOutcome.ColorCountRefused, null, null, null, current.RefusalText(), null));
                    NextColorCount();
                    return Continue();
                }
            }

            RunTry(ProfileOrder[profileIndex], settings.QueueSeedStart + seedIndex);
            seedIndex++;
            if (seedIndex >= settings.SeedsPerProfile)
            {
                seedIndex = 0;
                profileIndex++;
                if (profileIndex >= ProfileOrder.Count)
                {
                    // The rung is done. Harder rungs only help when something here was easier than the band.
                    profileIndex = 0;
                    rungIndex++;
                    if (!rungHadEasyTry || rungIndex >= ladder.Count)
                    {
                        NextColorCount();
                    }

                    rungHadEasyTry = false;
                }
            }

            if (measured >= settings.TryLimit)
            {
                searchDone = true;
            }

            return Continue();
        }

        /// <summary>Stops the search; the best result so far is kept, without the confirmation measure.</summary>
        public void Cancel()
        {
            if (finished)
            {
                return;
            }

            cancelled = true;
            pendingConfirm = -1;
            searchDone = true;
            finished = true;
        }

        /// <summary>Runs every remaining step.</summary>
        public ConversionResult RunToEnd()
        {
            while (Step())
            {
            }

            return Result();
        }

        /// <summary>The result as it stands; final once <see cref="IsFinished"/>.</summary>
        public ConversionResult Result()
        {
            var bestIndex = BestIndex();
            var best = bestIndex >= 0 ? tries[bestIndex] : null;
            var bestColors = bestIndex >= 0 ? tryColors[bestIndex] : null;
            var confirmed = best?.ConfirmedPercent;
            Verdict verdict;
            if (best == null)
            {
                var anyBuilt = false;
                foreach (var entry in tries)
                {
                    if (entry.Outcome != TryOutcome.ColorCountRefused)
                    {
                        anyBuilt = true;
                    }
                }

                verdict = prepared.IsRefused || !anyBuilt ? Verdict.Refused : Verdict.NoPlayableTry;
            }
            else
            {
                var percent = confirmed ?? best.MistakeLossPercent.Value;
                verdict = Distance(percent) == 0 ? Verdict.InBand : Verdict.Closest;
            }

            return new ConversionResult(fileName, id, name, options, prepared, new List<ColorCountResult>(colorResults), new List<LoopTry>(tries),
                best, bestColors, confirmed, verdict, cancelled, settings);
        }

        // After every step: a waiting confirmation runs next. When the search is over and no try was ever confirmed,
        // the closest measured try is confirmed once, so the verdict stands on the confirmation seeds; then the loop ends.
        private bool Continue()
        {
            if (finished || pendingConfirm >= 0)
            {
                return !finished;
            }

            if (searchDone)
            {
                var closest = settings.ConfirmSeeds > 0 && !AnyConfirmed() ? BestIndex() : -1;
                if (closest >= 0)
                {
                    pendingConfirm = closest;
                }
                else
                {
                    finished = true;
                }
            }

            return !finished;
        }

        private bool AnyConfirmed()
        {
            foreach (var entry in tries)
            {
                if (entry.ConfirmedPercent.HasValue)
                {
                    return true;
                }
            }

            return false;
        }

        // The kept try: among the confirmed tries the one closest to the band on the confirmation seeds; when none is
        // confirmed, the measured try closest on the search seeds. The earliest on a tie; -1 when nothing was measured.
        private int BestIndex()
        {
            var best = -1;
            var bestDistance = int.MaxValue;
            for (var i = 0; i < tries.Count; i++)
            {
                if (tries[i].ConfirmedDistance.HasValue && tries[i].ConfirmedDistance.Value < bestDistance)
                {
                    best = i;
                    bestDistance = tries[i].ConfirmedDistance.Value;
                }
            }

            if (best >= 0)
            {
                return best;
            }

            for (var i = 0; i < tries.Count; i++)
            {
                if (tries[i].BandDistance.HasValue && tries[i].BandDistance.Value < bestDistance)
                {
                    best = i;
                    bestDistance = tries[i].BandDistance.Value;
                }
            }

            return best;
        }

        // Measures the waiting try with the confirmation seeds. In the band: done. Out of it: the search goes on from
        // where it stopped (the ladder and the try limit are unchanged); if the search is already over the loop ends.
        private void ConfirmPending()
        {
            var index = pendingConfirm;
            pendingConfirm = -1;
            var percent = measure(tries[index].Level, settings.ConfirmSeeds);
            var distance = Distance(percent);
            tries[index] = tries[index].WithConfirmation(percent, distance);
            if (distance == 0 || searchDone)
            {
                searchDone = true;
                finished = true;
            }
        }

        private void NextColorCount()
        {
            current = null;
            rungIndex = 0;
            rungHadEasyTry = false;
            profileIndex = 0;
            seedIndex = 0;
            colorCount--;
            if (colorCount < options.ColorMin)
            {
                searchDone = true;
            }
        }

        private void RunTry(QueueProfile profile, int seed)
        {
            measured++;
            tryColors.Add(current);
            var board = current.Board;
            var (slots, hidden, links) = ladder[rungIndex];
            var request = new QueueRequest(id, name, profile, seed, settings.QueueColumnCount, settings.TrayCount(options.Tier), slots, hidden, links);
            var built = builder.Build(board, request);
            var colors = board.Palette.Count;
            if (!built.Succeeded)
            {
                tries.Add(new LoopTry(measured, colorCount, colors, profile, seed, 0, TryOutcome.BuildFailed, null, null, null, built.Error, null, slots, hidden, links));
                return;
            }

            var level = built.Level;
            var shooters = level.Queue.Cells.Count;
            var codes = LevelAssembly.ValidationCodes(level);
            if (codes.Length > 0)
            {
                tries.Add(new LoopTry(measured, colorCount, colors, profile, seed, shooters, TryOutcome.Invalid, null, null, null, codes, level, slots, hidden, links));
                return;
            }

            var clean = LevelSolver.Playable(level, config, new LookaheadPolicy(level, config, LookaheadSettings.Default));
            if (clean.Outcome != PlayOutcome.Won || !clean.HitDemandMatches)
            {
                tries.Add(new LoopTry(measured, colorCount, colors, profile, seed, shooters, TryOutcome.NotPlayable, clean.Outcome, null, null, null, level, slots, hidden, links));
                return;
            }

            var percent = measure(level, settings.MeasureSeeds);
            var entry = new LoopTry(
                measured, colorCount, colors, profile, seed, shooters, TryOutcome.Measured, clean.Outcome, percent, Distance(percent), null, level, slots, hidden, links);
            tries.Add(entry);
            if (percent < settings.BandMin(options.Tier))
            {
                rungHadEasyTry = true;
            }

            if (entry.BandDistance == 0)
            {
                // In the band on the search seeds: confirm it next. Without confirmation seeds this is the answer.
                if (settings.ConfirmSeeds > 0)
                {
                    pendingConfirm = tries.Count - 1;
                }
                else
                {
                    searchDone = true;
                }
            }
        }

        private int Distance(int percent)
        {
            var min = settings.BandMin(options.Tier);
            var max = settings.BandMax(options.Tier);
            return percent < min ? min - percent : percent > max ? percent - max : 0;
        }
    }
}
