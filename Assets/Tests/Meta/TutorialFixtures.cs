using System;
using System.Collections.Generic;
using LoopBlast.Meta;

namespace LoopBlast.Tests
{
    /// <summary>Tutorial scripts for the Module 35 tests: a complete valid one, and its pieces to break.</summary>
    public static class TutorialFixtures
    {
        /// <summary>A Tap step on <paramref name="kind"/> <paramref name="index"/>.</summary>
        public static TutorialStep Tap(StepStart start, StepTargetKind kind, int index, string text = "Tap it.") =>
            new TutorialStep(start, TutorialEvent.ShooterLaunched, new StepTarget(kind, index), StepEnd.Tap, TutorialEvent.ShooterLaunched, 0, text);

        /// <summary>A Tap step that starts on <paramref name="startEvent"/>.</summary>
        public static TutorialStep TapOnEvent(TutorialEvent startEvent, StepTargetKind kind, int index) =>
            new TutorialStep(StepStart.OnEvent, startEvent, new StepTarget(kind, index), StepEnd.Tap, TutorialEvent.ShooterLaunched, 0, "Now tap it.");

        /// <summary>A Ticks step on <paramref name="kind"/>.</summary>
        public static TutorialStep Wait(StepStart start, StepTargetKind kind, int ticks) =>
            new TutorialStep(start, TutorialEvent.ShooterLaunched, new StepTarget(kind, 0), StepEnd.Ticks, TutorialEvent.ShooterLaunched, ticks, "Watch.");

        /// <summary>An Event step ending on <paramref name="endEvent"/> or after <paramref name="bound"/> ticks.</summary>
        public static TutorialStep WaitFor(StepStart start, TutorialEvent endEvent, int bound) =>
            new TutorialStep(start, TutorialEvent.ShooterLaunched, new StepTarget(StepTargetKind.Board, 0), StepEnd.Event, endEvent, bound, "Watch it.");

        /// <summary>Level 1 as shipped: tap column 0, wait for the park, tap Slot 0.</summary>
        public static LevelTutorial PickShooter() => new LevelTutorial(Feature.TutorialPickShooter, new[]
        {
            Tap(StepStart.LevelStart, StepTargetKind.QueueFront, 0),
            WaitFor(StepStart.AfterPrevious, TutorialEvent.ShooterParked, 600),
            Tap(StepStart.AfterPrevious, StepTargetKind.Slot, 0)
        });

        /// <summary>Level 2: three taps and a wait on the tray counter.</summary>
        public static LevelTutorial FiveTrays() => new LevelTutorial(Feature.TutorialFiveTrays, new[]
        {
            Tap(StepStart.LevelStart, StepTargetKind.QueueFront, 0),
            Tap(StepStart.AfterPrevious, StepTargetKind.QueueFront, 1),
            Tap(StepStart.AfterPrevious, StepTargetKind.QueueFront, 2),
            Wait(StepStart.AfterPrevious, StepTargetKind.TrayCounter, 150)
        });

        /// <summary>Level 3 as shipped: a wait on the Slot row (the Slots-full tap is <see cref="SlotsFullStep"/>).</summary>
        public static LevelTutorial SlotsFull() => new LevelTutorial(Feature.TutorialSlotsFull, new[]
        {
            Wait(StepStart.LevelStart, StepTargetKind.SlotRow, 180)
        });

        /// <summary>The once-only Slots-full step as shipped (Module 38 follow-up): a tap on Slot 0 when the Slots fill.</summary>
        public static TutorialStep SlotsFullStep() => TapOnEvent(TutorialEvent.SlotsFull, StepTargetKind.Slot, 0);

        /// <summary>One card per Queue feature and Board Element, Key and Lock sharing one.</summary>
        public static List<FeatureCard> FeatureCards()
        {
            var cards = new List<FeatureCard>();
            foreach (Feature feature in Enum.GetValues(typeof(Feature)))
            {
                if (!TutorialScript.HasFeatureCard(feature) || feature == Feature.Key)
                {
                    continue;
                }

                var features = feature == Feature.Lock ? new[] { Feature.Lock, Feature.Key } : new[] { feature };
                cards.Add(new FeatureCard(features, feature.ToString(), "A line.", new[] { new PicturePart(PictureSprite.Cube, 0f, 0f, 0.5f, "#FF0000", "3") }));
            }

            return cards;
        }

        /// <summary>One card per booster.</summary>
        public static List<BoosterCard> BoosterCards()
        {
            var cards = new List<BoosterCard>();
            for (var i = 0; i < BoosterIds.Count; i++)
            {
                cards.Add(new BoosterCard((BoosterId)i, ((BoosterId)i).ToString(), "A booster line."));
            }

            return cards;
        }

        /// <summary>A complete valid script.</summary>
        public static TutorialScript Valid() => WithSlotsFullStep(SlotsFullStep());

        /// <summary>A valid script but for its once-only Slots-full step, <paramref name="step"/> (null for none).</summary>
        public static TutorialScript WithSlotsFullStep(TutorialStep step) =>
            new TutorialScript(new[] { PickShooter(), FiveTrays(), SlotsFull() }, FeatureCards(), BoosterCards(), null, step);

        /// <summary>A map card (Module 36) for <paramref name="features"/>.</summary>
        public static FeatureCard MapCard(params Feature[] features) =>
            new FeatureCard(features, features.Length > 0 ? features[0].ToString() : "None", "A map line.",
                new[] { new PicturePart(PictureSprite.Circle, 0f, 0f, 0.5f, "#FFC93C", string.Empty) });

        /// <summary>The three map cards of the shipped file: Daily rewards, Win Streak, Pixel Pass.</summary>
        public static List<FeatureCard> MapCards() => new List<FeatureCard>
        {
            MapCard(Feature.DailyRewards), MapCard(Feature.WinStreak), MapCard(Feature.PixelPass)
        };

        /// <summary>A valid script with <paramref name="mapCards"/>.</summary>
        public static TutorialScript WithMapCards(IReadOnlyList<FeatureCard> mapCards) =>
            new TutorialScript(new[] { PickShooter(), FiveTrays(), SlotsFull() }, FeatureCards(), BoosterCards(), mapCards, SlotsFullStep());

        /// <summary>A valid script with <paramref name="tutorial"/> in place of its own tutorial for that feature.</summary>
        public static TutorialScript With(LevelTutorial tutorial)
        {
            var list = new List<LevelTutorial>();
            foreach (var item in new[] { PickShooter(), FiveTrays(), SlotsFull() })
            {
                list.Add(item.Feature == tutorial.Feature ? tutorial : item);
            }

            return new TutorialScript(list, FeatureCards(), BoosterCards(), null, SlotsFullStep());
        }
    }
}
