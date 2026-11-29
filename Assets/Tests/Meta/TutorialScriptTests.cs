using System.Collections.Generic;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The tutorial data model and its validation against the unlock schedule (Module 35, D27, D69).</summary>
    public sealed class TutorialScriptTests
    {
        private static string Errors(TutorialScript script) => string.Join(" | ", script.Validate(UnlockSchedule.Default));

        [Test]
        public void Validate_CompleteScript_NoErrors()
        {
            CollectionAssert.IsEmpty(TutorialFixtures.Valid().Validate(UnlockSchedule.Default));
        }

        // Module 36: intro cards shown on the map for meta screens and events.
        [Test]
        public void Validate_MapCards_NoErrors()
        {
            CollectionAssert.IsEmpty(TutorialFixtures.WithMapCards(TutorialFixtures.MapCards()).Validate(UnlockSchedule.Default));
        }

        [Test]
        public void Validate_MapCardOnABoardElement_Named()
        {
            var script = TutorialFixtures.WithMapCards(new[] { TutorialFixtures.MapCard(Feature.Door) });

            StringAssert.Contains("Door is not a meta screen", Errors(script));
        }

        [Test]
        public void Validate_FeatureOnTwoMapCards_Named()
        {
            var script = TutorialFixtures.WithMapCards(new[] { TutorialFixtures.MapCard(Feature.WinStreak), TutorialFixtures.MapCard(Feature.WinStreak) });

            StringAssert.Contains("WinStreak is on 2 map cards", Errors(script));
        }

        [Test]
        public void Validate_MapCardSpanningLevels_Named()
        {
            var script = TutorialFixtures.WithMapCards(new[] { TutorialFixtures.MapCard(Feature.DailyRewards, Feature.PixelPass) });

            StringAssert.Contains("spans levels", Errors(script));
        }

        [Test]
        public void Validate_MapCardWithoutLineOrPicture_Named()
        {
            var card = new FeatureCard(new[] { Feature.DailyRewards }, "Daily", " ", new PicturePart[0]);

            var errors = Errors(TutorialFixtures.WithMapCards(new[] { card }));

            StringAssert.Contains("Map card 'Daily' has no line", errors);
            StringAssert.Contains("Map card 'Daily' picture must have", errors);
        }

        [Test]
        public void Validate_NoMapCards_StillValid()
        {
            CollectionAssert.IsEmpty(TutorialFixtures.WithMapCards(null).Validate(UnlockSchedule.Default));
        }

        [Test]
        public void MapCardsUnlockedAt_LevelOrder_OnlyUnlocked()
        {
            // Given in reverse, returned by level: Daily rewards (4), Win Streak (9), Pixel Pass (15).
            var script = TutorialFixtures.WithMapCards(new[]
            {
                TutorialFixtures.MapCard(Feature.PixelPass), TutorialFixtures.MapCard(Feature.WinStreak), TutorialFixtures.MapCard(Feature.DailyRewards)
            });

            Assert.AreEqual(0, script.MapCardsUnlockedAt(UnlockSchedule.Default, 3).Count);
            CollectionAssert.AreEqual(new[] { Feature.DailyRewards }, Features(script.MapCardsUnlockedAt(UnlockSchedule.Default, 4)));
            CollectionAssert.AreEqual(new[] { Feature.DailyRewards, Feature.WinStreak }, Features(script.MapCardsUnlockedAt(UnlockSchedule.Default, 14)));
            CollectionAssert.AreEqual(new[] { Feature.DailyRewards, Feature.WinStreak, Feature.PixelPass },
                Features(script.MapCardsUnlockedAt(UnlockSchedule.Default, 15)));
        }

        [Test]
        public void MapCards_NotLevelStartCards()
        {
            var script = TutorialFixtures.WithMapCards(TutorialFixtures.MapCards());

            CollectionAssert.IsEmpty(script.FeatureCardsAt(UnlockSchedule.Default, 4), "map cards never open in a level");
        }

        private static List<Feature> Features(IReadOnlyList<FeatureCard> cards)
        {
            var list = new List<Feature>();
            foreach (var card in cards)
            {
                list.Add(card.Features[0]);
            }

            return list;
        }

        [Test]
        public void Validate_TutorialFeatureWithoutSteps_Named()
        {
            var script = new TutorialScript(new[] { TutorialFixtures.PickShooter(), TutorialFixtures.FiveTrays() },
                TutorialFixtures.FeatureCards(), TutorialFixtures.BoosterCards());

            StringAssert.Contains("TutorialSlotsFull has no steps", Errors(script));
        }

        [Test]
        public void Validate_StepsOnAFeatureThatIsNoTutorial_Named()
        {
            var script = new TutorialScript(new[]
                {
                    TutorialFixtures.PickShooter(), TutorialFixtures.FiveTrays(), TutorialFixtures.SlotsFull(),
                    new LevelTutorial(Feature.Door, new[] { TutorialFixtures.Tap(StepStart.LevelStart, StepTargetKind.QueueFront, 0) })
                },
                TutorialFixtures.FeatureCards(), TutorialFixtures.BoosterCards());

            StringAssert.Contains("Door is not a Tutorial feature", Errors(script));
        }

        [Test]
        public void Validate_FirstStepAfterPrevious_Named()
        {
            var script = TutorialFixtures.With(new LevelTutorial(Feature.TutorialFiveTrays,
                new[] { TutorialFixtures.Tap(StepStart.AfterPrevious, StepTargetKind.QueueFront, 0) }));

            StringAssert.Contains("waits for a previous step but is the first", Errors(script));
        }

        // Board, SlotRow and TrayCounter are highlight only (plan review answer 4).
        [TestCase(StepTargetKind.Board)]
        [TestCase(StepTargetKind.SlotRow)]
        [TestCase(StepTargetKind.TrayCounter)]
        public void Validate_TapOnHighlightOnlyTarget_Named(StepTargetKind kind)
        {
            var script = TutorialFixtures.With(new LevelTutorial(Feature.TutorialFiveTrays,
                new[] { TutorialFixtures.Tap(StepStart.LevelStart, kind, 0) }));

            StringAssert.Contains("takes no taps", Errors(script));
        }

        [TestCase(0)]
        [TestCase(TutorialScript.MaxStepTicks + 1)]
        public void Validate_TicksOutOfRange_Named(int ticks)
        {
            var script = TutorialFixtures.With(new LevelTutorial(Feature.TutorialFiveTrays,
                new[] { TutorialFixtures.Wait(StepStart.LevelStart, StepTargetKind.TrayCounter, ticks) }));

            StringAssert.Contains("ticks must be within", Errors(script));
        }

        [Test]
        public void Validate_BoosterIndexOutOfRange_Named()
        {
            var script = TutorialFixtures.With(new LevelTutorial(Feature.TutorialFiveTrays,
                new[] { TutorialFixtures.Tap(StepStart.LevelStart, StepTargetKind.Booster, BoosterIds.Count) }));

            StringAssert.Contains("booster index", Errors(script));
        }

        [Test]
        public void Validate_EmptyText_Named()
        {
            var script = TutorialFixtures.With(new LevelTutorial(Feature.TutorialFiveTrays,
                new[] { TutorialFixtures.Tap(StepStart.LevelStart, StepTargetKind.QueueFront, 0, " ") }));

            StringAssert.Contains("has no text", Errors(script));
        }

        [Test]
        public void Validate_MissingFeatureCard_Named()
        {
            var cards = TutorialFixtures.FeatureCards();
            cards.RemoveAll(card => card.Features[0] == Feature.Wall);
            var script = new TutorialScript(TutorialFixtures.Valid().Tutorials, cards, TutorialFixtures.BoosterCards(), null, TutorialFixtures.SlotsFullStep());

            StringAssert.Contains("Wall has no New Feature card", Errors(script));
        }

        [Test]
        public void Validate_CardSpanningTwoLevels_Named()
        {
            var cards = TutorialFixtures.FeatureCards();
            cards.RemoveAll(card => card.Features[0] == Feature.Wall || card.Features[0] == Feature.Snake);
            cards.Add(new FeatureCard(new[] { Feature.Wall, Feature.Snake }, "Both", "Line.",
                new[] { new PicturePart(PictureSprite.Wall, 0f, 0f, 0.5f, string.Empty, string.Empty) }));
            var script = new TutorialScript(TutorialFixtures.Valid().Tutorials, cards, TutorialFixtures.BoosterCards(), null, TutorialFixtures.SlotsFullStep());

            StringAssert.Contains("spans levels", Errors(script));
        }

        // D65: no tier card; meta screens are Module 36.
        [TestCase(Feature.HardTier)]
        [TestCase(Feature.DailyRewards)]
        [TestCase(Feature.TutorialPickShooter)]
        public void Validate_CardForAFeatureWithoutCard_Named(Feature feature)
        {
            var cards = TutorialFixtures.FeatureCards();
            cards.Add(new FeatureCard(new[] { feature }, "Odd", "Line.", new[] { new PicturePart(PictureSprite.Cube, 0f, 0f, 0.5f, "", "") }));
            var script = new TutorialScript(TutorialFixtures.Valid().Tutorials, cards, TutorialFixtures.BoosterCards(), null, TutorialFixtures.SlotsFullStep());

            StringAssert.Contains($"{feature} is not a Queue feature or Board Element", Errors(script));
        }

        [Test]
        public void Validate_BadPicture_Named()
        {
            var parts = new List<PicturePart>();
            for (var i = 0; i <= TutorialScript.MaxPictureParts; i++)
            {
                parts.Add(new PicturePart(PictureSprite.Cube, 0f, 0f, i == 0 ? 0f : 0.2f, i == 1 ? "red" : string.Empty, string.Empty));
            }

            var cards = TutorialFixtures.FeatureCards();
            cards.RemoveAll(card => card.Features[0] == Feature.Wall);
            cards.Add(new FeatureCard(new[] { Feature.Wall }, "Wall", "Line.", parts));
            var errors = Errors(new TutorialScript(TutorialFixtures.Valid().Tutorials, cards, TutorialFixtures.BoosterCards(), null, TutorialFixtures.SlotsFullStep()));

            StringAssert.Contains("picture must have", errors);
            StringAssert.Contains("needs a size above 0", errors);
            StringAssert.Contains("is not #RRGGBB", errors);
        }

        private static string ErrorsWithWallPicture(params PicturePart[] picture)
        {
            var cards = TutorialFixtures.FeatureCards();
            cards.RemoveAll(card => card.Features[0] == Feature.Wall);
            cards.Add(new FeatureCard(new[] { Feature.Wall }, "Wall", "Line.", picture));
            return Errors(new TutorialScript(TutorialFixtures.Valid().Tutorials, cards, TutorialFixtures.BoosterCards(), null, TutorialFixtures.SlotsFullStep()));
        }

        private static PicturePart Part(PictureSprite sprite, int cells = 0) => new PicturePart(sprite, 0f, 0f, 0.4f, string.Empty, string.Empty, cells);

        // The Linked Shooters card draws the game's link: a LinkBar joins the two Bot parts after it.
        [Test]
        public void Validate_LinkBarJoiningTwoBots_NoErrors()
        {
            Assert.AreEqual(string.Empty, ErrorsWithWallPicture(Part(PictureSprite.LinkBar), Part(PictureSprite.BotBody), Part(PictureSprite.BotHidden)));
        }

        [Test]
        public void Validate_LinkBarNotFollowedByTwoBots_Named()
        {
            StringAssert.Contains("is a LinkBar", ErrorsWithWallPicture(Part(PictureSprite.LinkBar), Part(PictureSprite.BotBody), Part(PictureSprite.Cube)));
            StringAssert.Contains("is a LinkBar", ErrorsWithWallPicture(Part(PictureSprite.BotBody), Part(PictureSprite.LinkBar), Part(PictureSprite.BotBody)));
        }

        [Test]
        public void Validate_SnakeCells_CheckedAndOnlyForSnakes()
        {
            Assert.AreEqual(string.Empty, ErrorsWithWallPicture(Part(PictureSprite.Snake, TutorialScript.MinSnakeCells)));
            StringAssert.Contains("needs at least", ErrorsWithWallPicture(Part(PictureSprite.Snake, TutorialScript.MinSnakeCells - 1)));
            StringAssert.Contains("only a Snake part uses", ErrorsWithWallPicture(Part(PictureSprite.Cube, 3)));
        }

        [Test]
        public void Validate_BoosterWithoutCardOrTwoCards_Named()
        {
            var boosters = TutorialFixtures.BoosterCards();
            boosters.RemoveAt((int)BoosterId.Shuffle);
            boosters.Add(new BoosterCard(BoosterId.Hand, "Hand again", "Line."));
            var errors = Errors(new TutorialScript(TutorialFixtures.Valid().Tutorials, TutorialFixtures.FeatureCards(), boosters, null, TutorialFixtures.SlotsFullStep()));

            StringAssert.Contains("Booster Shuffle has no intro card", errors);
            StringAssert.Contains("Booster Hand has 2 intro cards", errors);
        }

        [Test]
        public void TutorialAt_TutorialLevels_FromTheSchedule()
        {
            var script = TutorialFixtures.Valid();

            Assert.AreEqual(Feature.TutorialPickShooter, script.TutorialAt(UnlockSchedule.Default, 1).Feature);
            Assert.AreEqual(Feature.TutorialFiveTrays, script.TutorialAt(UnlockSchedule.Default, 2).Feature);
            Assert.AreEqual(Feature.TutorialSlotsFull, script.TutorialAt(UnlockSchedule.Default, 3).Feature);
            Assert.IsNull(script.TutorialAt(UnlockSchedule.Default, 4));
        }

        // Plan review answer 5: Key and Lock share one card at level 13.
        [Test]
        public void FeatureCardsAt_KeyAndLockLevel_OneCard()
        {
            var cards = TutorialFixtures.Valid().FeatureCardsAt(UnlockSchedule.Default, UnlockSchedule.Default.LevelOf(Feature.Key));

            Assert.AreEqual(1, cards.Count);
            CollectionAssert.AreEquivalent(new[] { Feature.Lock, Feature.Key }, cards[0].Features);
        }

        [Test]
        public void FeatureCardsAt_HardPixelLevel_OnlyTheElementCard()
        {
            // Level 10 also brings the Hard tier and x2, which have no card.
            var cards = TutorialFixtures.Valid().FeatureCardsAt(UnlockSchedule.Default, 10);

            Assert.AreEqual(1, cards.Count);
            Assert.AreEqual(Feature.HardPixel, cards[0].Features[0]);
        }

        [Test]
        public void ChainStartOf_AfterPreviousSteps_BackToTheirChainStart()
        {
            var tutorial = TutorialFixtures.PickShooter();

            Assert.AreEqual(0, tutorial.ChainStartOf(0));
            Assert.AreEqual(0, tutorial.ChainStartOf(1));
            Assert.AreEqual(0, tutorial.ChainStartOf(2));
            var withEventStep = new LevelTutorial(Feature.TutorialSlotsFull, new[]
            {
                TutorialFixtures.Wait(StepStart.LevelStart, StepTargetKind.SlotRow, 180),
                TutorialFixtures.TapOnEvent(TutorialEvent.ShooterParked, StepTargetKind.Slot, 0)
            });
            Assert.AreEqual(1, withEventStep.ChainStartOf(1), "an OnEvent step starts its own chain");
        }

        // Module 38 follow-up: the once-only Slots-full step is required and begins on the Slots-full warning.
        [Test]
        public void Validate_NoSlotsFullStep_Named()
        {
            StringAssert.Contains("The Slots-full step is missing", Errors(TutorialFixtures.WithSlotsFullStep(null)));
        }

        [Test]
        public void Validate_SlotsFullStepOnAnotherEvent_Named()
        {
            var step = TutorialFixtures.TapOnEvent(TutorialEvent.ShooterParked, StepTargetKind.Slot, 0);

            StringAssert.Contains("The Slots-full step must start OnEvent SlotsFull", Errors(TutorialFixtures.WithSlotsFullStep(step)));
        }

        [Test]
        public void Validate_SlotsFullStepAtLevelStart_Named()
        {
            var step = TutorialFixtures.Tap(StepStart.LevelStart, StepTargetKind.Slot, 0);

            StringAssert.Contains("The Slots-full step must start OnEvent SlotsFull", Errors(TutorialFixtures.WithSlotsFullStep(step)));
        }

        [Test]
        public void Validate_SlotsFullStepTapOnAHighlight_Named()
        {
            var step = TutorialFixtures.TapOnEvent(TutorialEvent.SlotsFull, StepTargetKind.SlotRow, 0);

            StringAssert.Contains("The Slots-full step ends on a tap but its target SlotRow takes no taps",
                Errors(TutorialFixtures.WithSlotsFullStep(step)));
        }

        [Test]
        public void TutorialAt_Level3_OnlyTheSlotRowStep()
        {
            var steps = TutorialFixtures.Valid().TutorialAt(UnlockSchedule.Default, 3).Steps;

            Assert.AreEqual(1, steps.Count, "the Slots-full tap left level 3");
            Assert.AreEqual(StepTargetKind.SlotRow, steps[0].Target.Kind);
        }

        [TestCase("#FF8000", true)]
        [TestCase("#ff8000", true)]
        [TestCase("FF8000", false)]
        [TestCase("#FF80", false)]
        [TestCase("#GG8000", false)]
        public void TryParseHex_Cases(string hex, bool isValid)
        {
            Assert.AreEqual(isValid, TutorialScript.TryParseHex(hex, out var r, out var g, out var b));
            if (isValid)
            {
                Assert.AreEqual(0xFF, r);
                Assert.AreEqual(0x80, g);
                Assert.AreEqual(0x00, b);
            }
        }
    }
}
