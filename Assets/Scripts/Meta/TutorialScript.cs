using System;
using System.Collections.Generic;
using System.Globalization;

namespace LoopBlast.Meta
{
    /// <summary>When a tutorial step begins (Module 35).</summary>
    public enum StepStart
    {
        /// <summary>When the level starts (or restarts): the first step of a chain.</summary>
        LevelStart = 0,

        /// <summary>Right after the step before it ends; part of that step's chain.</summary>
        AfterPrevious = 1,

        /// <summary>The first time <see cref="TutorialStep.StartEvent"/> happens: the first step of a chain.</summary>
        OnEvent = 2
    }

    /// <summary>How a tutorial step ends.</summary>
    public enum StepEnd
    {
        /// <summary>A tap on the target, which is sent to the game; the simulation waits for it.</summary>
        Tap = 0,

        /// <summary>A number of simulation ticks after the step began; the simulation runs.</summary>
        Ticks = 1,

        /// <summary>The first <see cref="TutorialStep.EndEvent"/> (or the tick bound, so it never hangs); the simulation runs.</summary>
        Event = 2
    }

    /// <summary>What a tutorial step points at.</summary>
    public enum StepTargetKind
    {
        /// <summary>A Queue column's front entry; Index is the column. Tappable.</summary>
        QueueFront = 0,

        /// <summary>A Slot; Index is the Slot. Tappable.</summary>
        Slot = 1,

        /// <summary>A booster button; Index is the <see cref="BoosterId"/>. Tappable.</summary>
        Booster = 2,

        /// <summary>A rectangle of Board cells, or the whole Board. Highlight only.</summary>
        Board = 3,

        /// <summary>The whole Slot row. Highlight only.</summary>
        SlotRow = 4,

        /// <summary>The free Tray counter at the Gate. Highlight only.</summary>
        TrayCounter = 5
    }

    /// <summary>Simulation happenings a tutorial step can wait for (mapped from the Simulation's events by Runtime).</summary>
    public enum TutorialEvent
    {
        /// <summary>A Shooter took a Tray.</summary>
        ShooterLaunched = 0,

        /// <summary>A Shooter parked in a Slot.</summary>
        ShooterParked = 1,

        /// <summary>A Shooter ran out of Ammo and vanished.</summary>
        ShooterVanished = 2,

        /// <summary>Every Slot is taken while Shooters ride (the Slots-full warning).</summary>
        SlotsFull = 3,

        /// <summary>The Finale began.</summary>
        FinaleEntered = 4
    }

    /// <summary>The game sprites a card picture can be built from (Runtime maps each one to its sprite).</summary>
    public enum PictureSprite
    {
        /// <summary>A Bot, tinted.</summary>
        BotBody,

        /// <summary>The hidden "?" Bot.</summary>
        BotHidden,

        /// <summary>A Cube, tinted.</summary>
        Cube,

        /// <summary>A Hard Pixel, tinted.</summary>
        HardPixel,

        /// <summary>A Wall tile.</summary>
        Wall,

        /// <summary>An Ice Block.</summary>
        Ice,

        /// <summary>A Plank.</summary>
        Plank,

        /// <summary>A Hammer.</summary>
        Hammer,

        /// <summary>A Pixel Pipe, tinted.</summary>
        Pipe,

        /// <summary>A Door bar, tinted.</summary>
        DoorBar,

        /// <summary>A Door housing.</summary>
        DoorHousing,

        /// <summary>A Snake head, tinted.</summary>
        SnakeHead,

        /// <summary>A Snake nest, tinted.</summary>
        SnakeNest,

        /// <summary>A Key.</summary>
        Key,

        /// <summary>A Lock.</summary>
        Lock,

        /// <summary>A plain square, tinted.</summary>
        Square,

        /// <summary>A plain circle, tinted.</summary>
        Circle,

        /// <summary>The chevron arrow, tinted.</summary>
        Chevron,

        /// <summary>
        /// The link between two linked Bots, drawn as in the Queue (rim, fill and bolts, under the Bots). It joins the
        /// next two parts, which must be Bots; its own position and size are not used.
        /// </summary>
        LinkBar,

        /// <summary>
        /// A Shooter Tube's pocket and its "x{n}" label pill, drawn as in the Queue behind and over the Bot at this
        /// part's position and size; the part's text is the label.
        /// </summary>
        TubePocket,

        /// <summary>
        /// A whole straight Snake drawn as on the Board (head, body strip, nest), <see cref="PicturePart.Cells"/>
        /// cells long, centred on the part, the part's size one cell, the head on the right; tinted.
        /// </summary>
        Snake,

        /// <summary>The Pixel Pass star (Module 37, D71), a full-colour image since Module 39; never the Key's sprite.</summary>
        Star,

        /// <summary>The coin image (Module 39, D73); full colour, so the part's colour should be white.</summary>
        Coin,

        /// <summary>The Win Streak flame image (Module 39, D73); full colour.</summary>
        Streak,

        /// <summary>The Win Streak chest image (Module 39, D73); full colour.</summary>
        Chest,

        /// <summary>The daily rewards gift, the icon of the map's Daily button (Module 41 review fixes); full colour.</summary>
        Gift
    }

    /// <summary>What a step points at: a kind and its index, and for <see cref="StepTargetKind.Board"/> an optional cell rectangle.</summary>
    public readonly struct StepTarget
    {
        /// <summary>Creates a target; a Board target with width 0 is the whole Board.</summary>
        public StepTarget(StepTargetKind kind, int index, int rectX = 0, int rectY = 0, int rectWidth = 0, int rectHeight = 0)
        {
            Kind = kind;
            Index = index;
            RectX = rectX;
            RectY = rectY;
            RectWidth = rectWidth;
            RectHeight = rectHeight;
        }

        /// <summary>The kind.</summary>
        public StepTargetKind Kind { get; }

        /// <summary>Column, Slot or booster; 0 for the others.</summary>
        public int Index { get; }

        /// <summary>Board rectangle, lowest cell x.</summary>
        public int RectX { get; }

        /// <summary>Board rectangle, lowest cell y (row 0 at the top, as in the level file).</summary>
        public int RectY { get; }

        /// <summary>Board rectangle width in cells; 0 means the whole Board.</summary>
        public int RectWidth { get; }

        /// <summary>Board rectangle height in cells.</summary>
        public int RectHeight { get; }

        /// <summary>Whether a Board target covers the whole Board.</summary>
        public bool IsWholeBoard => RectWidth == 0;

        /// <summary>Whether a tap on this target can end a step (Queue front, Slot, booster button).</summary>
        public bool IsTappable => IsTappableKind(Kind);

        /// <summary>Whether targets of <paramref name="kind"/> take taps.</summary>
        public static bool IsTappableKind(StepTargetKind kind) =>
            kind == StepTargetKind.QueueFront || kind == StepTargetKind.Slot || kind == StepTargetKind.Booster;
    }

    /// <summary>One forced tutorial step: when it starts, what it points at, how it ends and its text.</summary>
    public sealed class TutorialStep
    {
        /// <summary>Creates a step; <see cref="TutorialScript.Validate"/> checks the combination.</summary>
        public TutorialStep(StepStart start, TutorialEvent startEvent, StepTarget target, StepEnd end, TutorialEvent endEvent, int ticks, string text)
        {
            Start = start;
            StartEvent = startEvent;
            Target = target;
            End = end;
            EndEvent = endEvent;
            Ticks = ticks;
            Text = text ?? string.Empty;
        }

        /// <summary>When it begins.</summary>
        public StepStart Start { get; }

        /// <summary>The event that begins it when <see cref="Start"/> is OnEvent.</summary>
        public TutorialEvent StartEvent { get; }

        /// <summary>What it points at.</summary>
        public StepTarget Target { get; }

        /// <summary>How it ends.</summary>
        public StepEnd End { get; }

        /// <summary>The event that ends it when <see cref="End"/> is Event.</summary>
        public TutorialEvent EndEvent { get; }

        /// <summary>Ticks until it ends (Ticks), or the bound after which an Event step ends anyway; unused for Tap.</summary>
        public int Ticks { get; }

        /// <summary>The panel text.</summary>
        public string Text { get; }

        /// <summary>Whether the step begins a chain (a restart resumes at the start of the unfinished chain).</summary>
        public bool IsChainStart => Start != StepStart.AfterPrevious;
    }

    /// <summary>The forced steps of one Tutorial feature; its level is the feature's level in <see cref="UnlockSchedule"/>.</summary>
    public sealed class LevelTutorial
    {
        private readonly TutorialStep[] steps;

        /// <summary>Creates the steps of <paramref name="feature"/>.</summary>
        public LevelTutorial(Feature feature, IReadOnlyList<TutorialStep> steps)
        {
            Feature = feature;
            this.steps = Copy(steps);
        }

        /// <summary>The Tutorial feature.</summary>
        public Feature Feature { get; }

        /// <summary>The steps in order.</summary>
        public IReadOnlyList<TutorialStep> Steps => steps;

        /// <summary>The index of the first step of the chain holding step <paramref name="index"/>.</summary>
        public int ChainStartOf(int index)
        {
            var i = Math.Min(Math.Max(index, 0), steps.Length - 1);
            while (i > 0 && !steps[i].IsChainStart)
            {
                i--;
            }

            return i;
        }

        internal static T[] Copy<T>(IReadOnlyList<T> source)
        {
            var list = source ?? new T[0];
            var copy = new T[list.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = list[i];
            }

            return copy;
        }
    }

    /// <summary>One part of a card picture: a sprite at a place in the picture box, with an optional tint and text.</summary>
    public sealed class PicturePart
    {
        /// <summary>Creates a part. <paramref name="colorHex"/> is "#RRGGBB" or empty (the sprite's own colours).</summary>
        public PicturePart(PictureSprite sprite, float x, float y, float size, string colorHex, string text, int cells = 0)
        {
            Sprite = sprite;
            X = x;
            Y = y;
            Size = size;
            ColorHex = colorHex ?? string.Empty;
            Text = text ?? string.Empty;
            Cells = cells;
        }

        /// <summary>Length in cells of a <see cref="PictureSprite.Snake"/> part (nest included); 0 for every other part.</summary>
        public int Cells { get; }

        /// <summary>Whether <paramref name="sprite"/> is a Bot, the only part a <see cref="PictureSprite.LinkBar"/> may join.</summary>
        public static bool IsBot(PictureSprite sprite) => sprite == PictureSprite.BotBody || sprite == PictureSprite.BotHidden;

        /// <summary>The sprite.</summary>
        public PictureSprite Sprite { get; }

        /// <summary>Centre x in picture-box units (-0.5 to 0.5 is the box).</summary>
        public float X { get; }

        /// <summary>Centre y in picture-box units.</summary>
        public float Y { get; }

        /// <summary>Size of the longer side in picture-box units.</summary>
        public float Size { get; }

        /// <summary>The tint, "#RRGGBB", or empty.</summary>
        public string ColorHex { get; }

        /// <summary>A number or mark drawn on the part (a count, "?"), or empty.</summary>
        public string Text { get; }
    }

    /// <summary>A New Feature card: the features it introduces (one level), its name, one line and its picture.</summary>
    public sealed class FeatureCard
    {
        private readonly Feature[] features;
        private readonly PicturePart[] picture;

        /// <summary>Creates a card.</summary>
        public FeatureCard(IReadOnlyList<Feature> features, string title, string line, IReadOnlyList<PicturePart> picture)
        {
            this.features = LevelTutorial.Copy(features);
            Title = title ?? string.Empty;
            Line = line ?? string.Empty;
            this.picture = LevelTutorial.Copy(picture);
        }

        /// <summary>The features it introduces (Key and Lock share one card).</summary>
        public IReadOnlyList<Feature> Features => features;

        /// <summary>The name.</summary>
        public string Title { get; }

        /// <summary>The one line.</summary>
        public string Line { get; }

        /// <summary>The picture parts, drawn in order.</summary>
        public IReadOnlyList<PicturePart> Picture => picture;
    }

    /// <summary>A booster intro card: the booster, its name and one line.</summary>
    public sealed class BoosterCard
    {
        /// <summary>Creates a card.</summary>
        public BoosterCard(BoosterId booster, string title, string line)
        {
            Booster = booster;
            Title = title ?? string.Empty;
            Line = line ?? string.Empty;
        }

        /// <summary>The booster.</summary>
        public BoosterId Booster { get; }

        /// <summary>The name.</summary>
        public string Title { get; }

        /// <summary>The one line.</summary>
        public string Line { get; }
    }

    /// <summary>
    /// The tutorial data file as a model (Module 35, D69): forced steps per Tutorial
    /// feature, New Feature cards and booster intro cards with their texts. Levels
    /// are never stored here; they come from <see cref="UnlockSchedule"/> (D27).
    /// Immutable; <see cref="Validate"/> lists everything wrong with it.
    /// </summary>
    public sealed class TutorialScript
    {
        /// <summary>The longest Ticks step, and the largest bound of an Event step (one minute at 60 ticks).</summary>
        public const int MaxStepTicks = 3600;

        /// <summary>The most parts a card picture may have.</summary>
        public const int MaxPictureParts = 12;

        /// <summary>The shortest Snake part: a head cell and the nest.</summary>
        public const int MinSnakeCells = 2;

        private readonly LevelTutorial[] tutorials;
        private readonly FeatureCard[] featureCards;
        private readonly BoosterCard[] boosterCards;
        private readonly FeatureCard[] mapCards;

        /// <summary>Creates a script without map cards; nothing is checked here (see <see cref="Validate"/>).</summary>
        public TutorialScript(IReadOnlyList<LevelTutorial> tutorials, IReadOnlyList<FeatureCard> featureCards, IReadOnlyList<BoosterCard> boosterCards)
            : this(tutorials, featureCards, boosterCards, null)
        {
        }

        /// <summary>Creates a script with the map's intro cards (Module 36); nothing is checked here (see <see cref="Validate"/>).</summary>
        public TutorialScript(IReadOnlyList<LevelTutorial> tutorials, IReadOnlyList<FeatureCard> featureCards, IReadOnlyList<BoosterCard> boosterCards,
            IReadOnlyList<FeatureCard> mapCards)
            : this(tutorials, featureCards, boosterCards, mapCards, null)
        {
        }

        /// <summary>
        /// Creates a script with the map's intro cards and the once-only Slots-full step (Module 38 follow-up); nothing
        /// is checked here (see <see cref="Validate"/>).
        /// </summary>
        public TutorialScript(IReadOnlyList<LevelTutorial> tutorials, IReadOnlyList<FeatureCard> featureCards, IReadOnlyList<BoosterCard> boosterCards,
            IReadOnlyList<FeatureCard> mapCards, TutorialStep slotsFullStep)
        {
            this.tutorials = LevelTutorial.Copy(tutorials);
            this.featureCards = LevelTutorial.Copy(featureCards);
            this.boosterCards = LevelTutorial.Copy(boosterCards);
            this.mapCards = LevelTutorial.Copy(mapCards);
            SlotsFullStep = slotsFullStep;
        }

        /// <summary>
        /// The once-only Slots-full step (Module 38 follow-up): it belongs to no level and shows the first time the
        /// Slots-full warning comes on in any campaign level, until it was seen; null when the file has none.
        /// </summary>
        public TutorialStep SlotsFullStep { get; }

        /// <summary>
        /// The intro cards shown on the map, not in a level (Module 36, D70): meta screens and events such as Daily
        /// rewards, Win Streak and Pixel Pass, in file order.
        /// </summary>
        public IReadOnlyList<FeatureCard> MapCards => mapCards;

        /// <summary>Whether a feature may get a map card: a meta screen or event (category MetaScreen).</summary>
        public static bool HasMapCard(Feature feature) => UnlockSchedule.CategoryOf(feature) == FeatureCategory.MetaScreen;

        /// <summary>
        /// The map cards whose features are all unlocked at <paramref name="currentLevel"/>, ordered by their level and
        /// then by <see cref="Feature"/> order; seen flags are the caller's to check.
        /// </summary>
        public IReadOnlyList<FeatureCard> MapCardsUnlockedAt(UnlockSchedule schedule, int currentLevel)
        {
            if (schedule == null)
            {
                throw new ArgumentNullException(nameof(schedule));
            }

            var result = new List<FeatureCard>();
            foreach (var card in mapCards)
            {
                if (card == null || card.Features.Count == 0)
                {
                    continue;
                }

                var isUnlocked = true;
                foreach (var feature in card.Features)
                {
                    isUnlocked &= schedule.IsUnlocked(feature, currentLevel);
                }

                if (isUnlocked)
                {
                    result.Add(card);
                }
            }

            result.Sort((a, b) =>
            {
                var byLevel = schedule.LevelOf(a.Features[0]).CompareTo(schedule.LevelOf(b.Features[0]));
                return byLevel != 0 ? byLevel : ((int)a.Features[0]).CompareTo((int)b.Features[0]);
            });
            return result;
        }

        /// <summary>The tutorials in file order.</summary>
        public IReadOnlyList<LevelTutorial> Tutorials => tutorials;

        /// <summary>The New Feature cards in file order.</summary>
        public IReadOnlyList<FeatureCard> FeatureCards => featureCards;

        /// <summary>The booster cards in file order.</summary>
        public IReadOnlyList<BoosterCard> BoosterCards => boosterCards;

        /// <summary>The tutorial of the Tutorial feature introduced at <paramref name="level"/>, or null.</summary>
        public LevelTutorial TutorialAt(UnlockSchedule schedule, int level)
        {
            foreach (var feature in schedule.IntroducedAt(level))
            {
                if (UnlockSchedule.CategoryOf(feature) != FeatureCategory.Tutorial)
                {
                    continue;
                }

                foreach (var tutorial in tutorials)
                {
                    if (tutorial.Feature == feature)
                    {
                        return tutorial;
                    }
                }
            }

            return null;
        }

        /// <summary>The feature cards whose features are introduced at <paramref name="level"/>, in schedule feature order.</summary>
        public IReadOnlyList<FeatureCard> FeatureCardsAt(UnlockSchedule schedule, int level)
        {
            var result = new List<FeatureCard>();
            foreach (var feature in schedule.IntroducedAt(level))
            {
                foreach (var card in featureCards)
                {
                    if (!result.Contains(card) && Contains(card.Features, feature))
                    {
                        result.Add(card);
                    }
                }
            }

            return result;
        }

        private static bool Contains(IReadOnlyList<Feature> features, Feature feature)
        {
            for (var i = 0; i < features.Count; i++)
            {
                if (features[i] == feature)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The intro card of <paramref name="booster"/>, or null.</summary>
        public BoosterCard BoosterCardOf(BoosterId booster)
        {
            foreach (var card in boosterCards)
            {
                if (card.Booster == booster)
                {
                    return card;
                }
            }

            return null;
        }

        /// <summary>Whether a feature gets a New Feature card: Queue features and Board Elements (no tier or meta card, D65).</summary>
        public static bool HasFeatureCard(Feature feature)
        {
            var category = UnlockSchedule.CategoryOf(feature);
            return category == FeatureCategory.QueueFeature || category == FeatureCategory.BoardElement;
        }

        /// <summary>
        /// Every problem, named: a Tutorial feature without steps or with two lists, steps of a feature that is not a
        /// tutorial, a first step that waits for a previous one, a tap on a highlight-only target, a bad index or tick
        /// count, empty text; a card feature missing, doubled or outside the card categories, a card spanning two
        /// levels, an empty title or line, a picture of 0 or more than <see cref="MaxPictureParts"/> parts, a part
        /// with no size or a bad colour; a booster without a card or with two; a missing Slots-full step or one that
        /// does not start on the Slots-full event. Empty when the script is usable.
        /// </summary>
        public IReadOnlyList<string> Validate(UnlockSchedule schedule)
        {
            if (schedule == null)
            {
                throw new ArgumentNullException(nameof(schedule));
            }

            var errors = new List<string>();
            ValidateTutorials(errors);
            ValidateSlotsFullStep(errors);
            ValidateFeatureCards(schedule, errors);
            ValidateBoosterCards(errors);
            ValidateMapCards(schedule, errors);
            return errors;
        }

        // Module 36: map cards name only meta screens, each feature on at most one card, one level per card, with the
        // same text and picture rules as a New Feature card.
        private void ValidateMapCards(UnlockSchedule schedule, List<string> errors)
        {
            var cardCount = new int[Enum.GetValues(typeof(Feature)).Length];
            for (var c = 0; c < mapCards.Length; c++)
            {
                var card = mapCards[c];
                if (card == null)
                {
                    errors.Add($"Map card {c + 1} is empty.");
                    continue;
                }

                var name = $"Map card '{card.Title}'";
                if (card.Features.Count == 0)
                {
                    errors.Add($"{name} introduces no feature.");
                }

                var level = -1;
                foreach (var feature in card.Features)
                {
                    cardCount[(int)feature]++;
                    if (!HasMapCard(feature))
                    {
                        errors.Add($"{name}: {feature} is not a meta screen.");
                    }

                    var featureLevel = schedule.LevelOf(feature);
                    if (level >= 0 && featureLevel != level)
                    {
                        errors.Add($"{name} spans levels {level} and {featureLevel}.");
                    }

                    level = featureLevel;
                }

                ValidateCardBody(card, name, errors);
            }

            foreach (Feature feature in Enum.GetValues(typeof(Feature)))
            {
                if (cardCount[(int)feature] > 1)
                {
                    errors.Add($"{feature} is on {cardCount[(int)feature]} map cards.");
                }
            }
        }

        private void ValidateTutorials(List<string> errors)
        {
            foreach (Feature feature in Enum.GetValues(typeof(Feature)))
            {
                var isTutorial = UnlockSchedule.CategoryOf(feature) == FeatureCategory.Tutorial;
                var count = 0;
                foreach (var tutorial in tutorials)
                {
                    if (tutorial.Feature == feature)
                    {
                        count++;
                    }
                }

                if (isTutorial && count == 0)
                {
                    errors.Add($"Tutorial {feature} has no steps.");
                }
                else if (count > 1)
                {
                    errors.Add($"Tutorial {feature} is listed {count} times.");
                }
                else if (!isTutorial && count > 0)
                {
                    errors.Add($"{feature} is not a Tutorial feature and cannot have steps.");
                }
            }

            foreach (var tutorial in tutorials)
            {
                if (tutorial.Steps.Count == 0)
                {
                    errors.Add($"Tutorial {tutorial.Feature} lists no steps.");
                    continue;
                }

                for (var i = 0; i < tutorial.Steps.Count; i++)
                {
                    var step = tutorial.Steps[i];
                    var name = $"Tutorial {tutorial.Feature} step {i + 1}";
                    if (step == null)
                    {
                        errors.Add($"{name} is empty.");
                        continue;
                    }

                    if (i == 0 && step.Start == StepStart.AfterPrevious)
                    {
                        errors.Add($"{name} waits for a previous step but is the first.");
                    }

                    ValidateStep(step, name, errors);
                }
            }
        }

        // Module 38 follow-up: the once-only step must exist and begin on the Slots-full warning; otherwise a step's rules.
        private void ValidateSlotsFullStep(List<string> errors)
        {
            const string name = "The Slots-full step";
            if (SlotsFullStep == null)
            {
                errors.Add($"{name} is missing.");
                return;
            }

            if (SlotsFullStep.Start != StepStart.OnEvent || SlotsFullStep.StartEvent != TutorialEvent.SlotsFull)
            {
                errors.Add($"{name} must start OnEvent {TutorialEvent.SlotsFull}.");
            }

            ValidateStep(SlotsFullStep, name, errors);
        }

        // The text, target, tap and tick rules every step shares.
        private static void ValidateStep(TutorialStep step, string name, List<string> errors)
        {
            if (string.IsNullOrWhiteSpace(step.Text))
            {
                errors.Add($"{name} has no text.");
            }

            ValidateTarget(step.Target, name, errors);
            if (step.End == StepEnd.Tap && !step.Target.IsTappable)
            {
                errors.Add($"{name} ends on a tap but its target {step.Target.Kind} takes no taps.");
            }

            if (step.End != StepEnd.Tap && (step.Ticks < 1 || step.Ticks > MaxStepTicks))
            {
                errors.Add($"{name} ticks must be within 1..{MaxStepTicks} (is {step.Ticks}).");
            }
        }

        private static void ValidateTarget(StepTarget target, string name, List<string> errors)
        {
            switch (target.Kind)
            {
                case StepTargetKind.QueueFront:
                case StepTargetKind.Slot:
                    if (target.Index < 0)
                    {
                        errors.Add($"{name} target index cannot be negative (is {target.Index}).");
                    }

                    break;
                case StepTargetKind.Booster:
                    if (target.Index < 0 || target.Index >= BoosterIds.Count)
                    {
                        errors.Add($"{name} booster index must be within 0..{BoosterIds.Count - 1} (is {target.Index}).");
                    }

                    break;
                case StepTargetKind.Board:
                    if (!target.IsWholeBoard && (target.RectWidth < 1 || target.RectHeight < 1 || target.RectX < 0 || target.RectY < 0))
                    {
                        errors.Add($"{name} board rectangle needs a positive size and no negative corner.");
                    }

                    break;
            }
        }

        private void ValidateFeatureCards(UnlockSchedule schedule, List<string> errors)
        {
            var cardCount = new int[Enum.GetValues(typeof(Feature)).Length];
            for (var c = 0; c < featureCards.Length; c++)
            {
                var card = featureCards[c];
                var name = $"Feature card {c + 1}";
                if (card == null)
                {
                    errors.Add($"{name} is empty.");
                    continue;
                }

                name = $"Feature card '{card.Title}'";
                if (card.Features.Count == 0)
                {
                    errors.Add($"{name} introduces no feature.");
                }

                var level = -1;
                foreach (var feature in card.Features)
                {
                    cardCount[(int)feature]++;
                    if (!HasFeatureCard(feature))
                    {
                        errors.Add($"{name}: {feature} is not a Queue feature or Board Element.");
                    }

                    var featureLevel = schedule.LevelOf(feature);
                    if (level >= 0 && featureLevel != level)
                    {
                        errors.Add($"{name} spans levels {level} and {featureLevel}.");
                    }

                    level = featureLevel;
                }

                ValidateCardBody(card, name, errors);
            }

            foreach (Feature feature in Enum.GetValues(typeof(Feature)))
            {
                if (HasFeatureCard(feature) && cardCount[(int)feature] == 0)
                {
                    errors.Add($"{feature} has no New Feature card.");
                }
                else if (cardCount[(int)feature] > 1)
                {
                    errors.Add($"{feature} is on {cardCount[(int)feature]} New Feature cards.");
                }
            }
        }

        // The title, line and picture rules every card shares.
        private static void ValidateCardBody(FeatureCard card, string name, List<string> errors)
        {
            if (string.IsNullOrWhiteSpace(card.Title))
            {
                errors.Add($"{name} has no title.");
            }

            if (string.IsNullOrWhiteSpace(card.Line))
            {
                errors.Add($"{name} has no line.");
            }

            if (card.Picture.Count == 0 || card.Picture.Count > MaxPictureParts)
            {
                errors.Add($"{name} picture must have 1..{MaxPictureParts} parts (has {card.Picture.Count}).");
            }

            for (var p = 0; p < card.Picture.Count; p++)
            {
                var part = card.Picture[p];
                if (part == null)
                {
                    errors.Add($"{name} picture part {p + 1} is empty.");
                    continue;
                }

                if (!(part.Size > 0f))
                {
                    errors.Add($"{name} picture part {p + 1} needs a size above 0.");
                }

                if (part.ColorHex.Length > 0 && !TryParseHex(part.ColorHex, out _, out _, out _))
                {
                    errors.Add($"{name} picture part {p + 1} colour '{part.ColorHex}' is not #RRGGBB.");
                }

                if (part.Sprite == PictureSprite.LinkBar && !JoinsTwoBots(card.Picture, p))
                {
                    errors.Add($"{name} picture part {p + 1} is a LinkBar; the next two parts must be Bots.");
                }

                if (part.Sprite == PictureSprite.Snake && part.Cells < MinSnakeCells)
                {
                    errors.Add($"{name} picture part {p + 1} is a Snake of {part.Cells} cells; it needs at least {MinSnakeCells}.");
                }
                else if (part.Sprite != PictureSprite.Snake && part.Cells != 0)
                {
                    errors.Add($"{name} picture part {p + 1} gives cells, which only a Snake part uses.");
                }
            }
        }

        private static bool JoinsTwoBots(IReadOnlyList<PicturePart> picture, int index) =>
            index + 2 < picture.Count && picture[index + 1] != null && picture[index + 2] != null
            && PicturePart.IsBot(picture[index + 1].Sprite) && PicturePart.IsBot(picture[index + 2].Sprite);

        private void ValidateBoosterCards(List<string> errors)
        {
            var counts = new int[BoosterIds.Count];
            foreach (var card in boosterCards)
            {
                if (card == null)
                {
                    errors.Add("A booster card is empty.");
                    continue;
                }

                counts[(int)card.Booster]++;
                if (string.IsNullOrWhiteSpace(card.Title))
                {
                    errors.Add($"Booster card {card.Booster} has no title.");
                }

                if (string.IsNullOrWhiteSpace(card.Line))
                {
                    errors.Add($"Booster card {card.Booster} has no line.");
                }
            }

            for (var i = 0; i < BoosterIds.Count; i++)
            {
                if (counts[i] == 0)
                {
                    errors.Add($"Booster {(BoosterId)i} has no intro card.");
                }
                else if (counts[i] > 1)
                {
                    errors.Add($"Booster {(BoosterId)i} has {counts[i]} intro cards.");
                }
            }
        }

        /// <summary>Reads "#RRGGBB" into its three bytes; false for anything else.</summary>
        public static bool TryParseHex(string hex, out byte r, out byte g, out byte b)
        {
            r = g = b = 0;
            if (hex == null || hex.Length != 7 || hex[0] != '#')
            {
                return false;
            }

            if (!int.TryParse(hex.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value))
            {
                return false;
            }

            r = (byte)((value >> 16) & 0xFF);
            g = (byte)((value >> 8) & 0xFF);
            b = (byte)(value & 0xFF);
            return true;
        }
    }
}
