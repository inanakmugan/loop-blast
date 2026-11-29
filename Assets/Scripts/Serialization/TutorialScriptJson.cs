using System;
using System.Collections.Generic;
using LoopBlast.Meta;
using UnityEngine;

namespace LoopBlast.Serialization
{
    /// <summary>
    /// Reads the tutorial data file into a <see cref="TutorialScript"/> (Module 35).
    /// Text that is not the file (empty, not JSON, another format, an unknown enum
    /// name) throws <see cref="FormatException"/> naming the entry; whether the
    /// content makes sense against the unlock schedule is
    /// <see cref="TutorialScript.Validate"/>'s job, so a reader of the file can
    /// list every problem at once.
    /// </summary>
    public static class TutorialScriptJson
    {
        /// <summary>The format this build reads.</summary>
        public const int FormatVersion = 1;

        /// <summary>The file under Resources, without extension.</summary>
        public const string ResourcePath = "Tutorial/tutorials";

        /// <summary>The script in <paramref name="json"/>; throws <see cref="FormatException"/> on text that is not the file.</summary>
        public static TutorialScript Read(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new FormatException("The tutorial file is empty.");
            }

            var dto = JsonUtility.FromJson<TutorialScriptDto>(json);
            if (dto == null)
            {
                throw new FormatException("The tutorial file is not a JSON object.");
            }

            if (dto.formatVersion != FormatVersion)
            {
                throw new FormatException($"Tutorial file format {dto.formatVersion} is not readable by this build (format {FormatVersion}).");
            }

            return ToModel(dto);
        }

        /// <summary>The model of <paramref name="dto"/>; see <see cref="Read"/>.</summary>
        public static TutorialScript ToModel(TutorialScriptDto dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            var tutorials = new List<LevelTutorial>();
            var tutorialDtos = dto.tutorials ?? new LevelTutorialDto[0];
            for (var t = 0; t < tutorialDtos.Length; t++)
            {
                var item = tutorialDtos[t] ?? throw new FormatException($"Tutorial {t + 1} is empty.");
                var feature = Parse<Feature>(item.feature, $"tutorial {t + 1} feature");
                var steps = new List<TutorialStep>();
                var stepDtos = item.steps ?? new TutorialStepDto[0];
                for (var s = 0; s < stepDtos.Length; s++)
                {
                    var name = $"tutorial {feature} step {s + 1}";
                    steps.Add(Step(stepDtos[s] ?? throw new FormatException($"The {name} is empty."), name));
                }

                tutorials.Add(new LevelTutorial(feature, steps));
            }

            var slotsFullStep = dto.slotsFullStep == null || string.IsNullOrEmpty(dto.slotsFullStep.start)
                ? null
                : Step(dto.slotsFullStep, "Slots-full step");

            var cards = Cards(dto.featureCards, "feature card");
            var mapCards = Cards(dto.mapCards, "map card");

            var boosterCards = new List<BoosterCard>();
            var boosterDtos = dto.boosterCards ?? new BoosterCardDto[0];
            for (var b = 0; b < boosterDtos.Length; b++)
            {
                var item = boosterDtos[b] ?? throw new FormatException($"Booster card {b + 1} is empty.");
                boosterCards.Add(new BoosterCard(Parse<BoosterId>(item.booster, $"booster card {b + 1}"), item.title, item.line));
            }

            return new TutorialScript(tutorials, cards, boosterCards, mapCards, slotsFullStep);
        }

        // One step; enum names are checked, the combination is TutorialScript.Validate's.
        private static TutorialStep Step(TutorialStepDto step, string name)
        {
            var start = Parse<StepStart>(step.start, name + " start");
            var end = Parse<StepEnd>(step.end, name + " end");
            var startEvent = start == StepStart.OnEvent ? Parse<TutorialEvent>(step.startEvent, name + " startEvent") : default;
            var endEvent = end == StepEnd.Event ? Parse<TutorialEvent>(step.endEvent, name + " endEvent") : default;
            var target = new StepTarget(Parse<StepTargetKind>(step.target, name + " target"), step.index, step.rectX, step.rectY,
                step.rectWidth, step.rectHeight);
            return new TutorialStep(start, startEvent, target, end, endEvent, step.ticks, step.text);
        }

        // New Feature cards and map cards share one shape (Module 36).
        private static List<FeatureCard> Cards(FeatureCardDto[] source, string kind)
        {
            var cards = new List<FeatureCard>();
            var cardDtos = source ?? new FeatureCardDto[0];
            for (var c = 0; c < cardDtos.Length; c++)
            {
                var item = cardDtos[c] ?? throw new FormatException($"The {kind} {c + 1} is empty.");
                var name = $"{kind} {c + 1} ('{item.title}')";
                var features = new List<Feature>();
                foreach (var featureName in item.features ?? new string[0])
                {
                    features.Add(Parse<Feature>(featureName, name + " feature"));
                }

                var parts = new List<PicturePart>();
                var partDtos = item.picture ?? new PicturePartDto[0];
                for (var p = 0; p < partDtos.Length; p++)
                {
                    var part = partDtos[p] ?? throw new FormatException($"Picture part {p + 1} of {name} is empty.");
                    parts.Add(new PicturePart(Parse<PictureSprite>(part.sprite, $"{name} part {p + 1} sprite"), part.x, part.y, part.size, part.color,
                        part.text, part.cells));
                }

                cards.Add(new FeatureCard(features, item.title, item.line, parts));
            }

            return cards;
        }

        // An enum value by its exact name; numbers and unknown names are refused.
        private static T Parse<T>(string name, string what) where T : struct
        {
            if (string.IsNullOrEmpty(name) || char.IsDigit(name[0]) || name[0] == '-'
                || !Enum.TryParse(name, false, out T value) || !Enum.IsDefined(typeof(T), value))
            {
                throw new FormatException($"The {what} '{name}' is not a {typeof(T).Name}.");
            }

            return value;
        }
    }
}
