using System;

namespace LoopBlast.Serialization
{
    /// <summary>
    /// JSON shape of the tutorial data file, Assets/Resources/Tutorial/tutorials.json
    /// (Module 35). Public fields because JsonUtility needs them. Enum values are
    /// written by name (Meta.Feature, StepStart, StepEnd, StepTargetKind,
    /// TutorialEvent, PictureSprite, BoosterId) so the file reads as text and
    /// survives a reordered enum; <see cref="TutorialScriptJson"/> rejects unknown names.
    /// </summary>
    [Serializable]
    public sealed class TutorialScriptDto
    {
        /// <summary>File format (<see cref="TutorialScriptJson.FormatVersion"/>).</summary>
        public int formatVersion;

        /// <summary>Forced steps per Tutorial feature.</summary>
        public LevelTutorialDto[] tutorials = new LevelTutorialDto[0];

        /// <summary>New Feature cards.</summary>
        public FeatureCardDto[] featureCards = new FeatureCardDto[0];

        /// <summary>Booster intro cards.</summary>
        public BoosterCardDto[] boosterCards = new BoosterCardDto[0];

        /// <summary>Intro cards shown on the map for meta screens and events (Module 36); absent means none.</summary>
        public FeatureCardDto[] mapCards = new FeatureCardDto[0];

        /// <summary>
        /// The once-only Slots-full step of any campaign level (Module 38 follow-up). JsonUtility fills an absent
        /// object with defaults, so a step without a start reads as none.
        /// </summary>
        public TutorialStepDto slotsFullStep;
    }

    /// <summary>JSON shape of <see cref="Meta.LevelTutorial"/>.</summary>
    [Serializable]
    public sealed class LevelTutorialDto
    {
        /// <summary>The Tutorial feature's name; its level is the schedule's.</summary>
        public string feature = string.Empty;

        /// <summary>The steps in order.</summary>
        public TutorialStepDto[] steps = new TutorialStepDto[0];
    }

    /// <summary>JSON shape of <see cref="Meta.TutorialStep"/>.</summary>
    [Serializable]
    public sealed class TutorialStepDto
    {
        /// <summary>LevelStart, AfterPrevious or OnEvent.</summary>
        public string start = string.Empty;

        /// <summary>The event of an OnEvent start; empty otherwise.</summary>
        public string startEvent = string.Empty;

        /// <summary>QueueFront, Slot, Booster, Board, SlotRow or TrayCounter.</summary>
        public string target = string.Empty;

        /// <summary>Column, Slot or booster index.</summary>
        public int index;

        /// <summary>Board rectangle, lowest x; with <see cref="rectWidth"/> 0 the whole Board.</summary>
        public int rectX;

        /// <summary>Board rectangle, lowest y (row 0 at the top).</summary>
        public int rectY;

        /// <summary>Board rectangle width in cells.</summary>
        public int rectWidth;

        /// <summary>Board rectangle height in cells.</summary>
        public int rectHeight;

        /// <summary>Tap, Ticks or Event.</summary>
        public string end = string.Empty;

        /// <summary>The event of an Event end; empty otherwise.</summary>
        public string endEvent = string.Empty;

        /// <summary>Ticks of a Ticks end, or the bound of an Event end.</summary>
        public int ticks;

        /// <summary>The panel text.</summary>
        public string text = string.Empty;
    }

    /// <summary>JSON shape of <see cref="Meta.FeatureCard"/>.</summary>
    [Serializable]
    public sealed class FeatureCardDto
    {
        /// <summary>Feature names introduced by the card.</summary>
        public string[] features = new string[0];

        /// <summary>The name.</summary>
        public string title = string.Empty;

        /// <summary>The one line.</summary>
        public string line = string.Empty;

        /// <summary>The picture parts.</summary>
        public PicturePartDto[] picture = new PicturePartDto[0];
    }

    /// <summary>JSON shape of <see cref="Meta.PicturePart"/>.</summary>
    [Serializable]
    public sealed class PicturePartDto
    {
        /// <summary>A PictureSprite name.</summary>
        public string sprite = string.Empty;

        /// <summary>Centre x in picture-box units.</summary>
        public float x;

        /// <summary>Centre y in picture-box units.</summary>
        public float y;

        /// <summary>Size of the longer side in picture-box units.</summary>
        public float size;

        /// <summary>"#RRGGBB" or empty.</summary>
        public string color = string.Empty;

        /// <summary>A number or mark on the part, or empty.</summary>
        public string text = string.Empty;

        /// <summary>A Snake part's length in cells; absent (0) for every other part.</summary>
        public int cells;
    }

    /// <summary>JSON shape of <see cref="Meta.BoosterCard"/>.</summary>
    [Serializable]
    public sealed class BoosterCardDto
    {
        /// <summary>A BoosterId name.</summary>
        public string booster = string.Empty;

        /// <summary>The name.</summary>
        public string title = string.Empty;

        /// <summary>The one line.</summary>
        public string line = string.Empty;
    }
}
