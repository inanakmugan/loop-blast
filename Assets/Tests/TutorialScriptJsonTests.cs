using System;
using LoopBlast.Meta;
using LoopBlast.Serialization;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The tutorial data file (Module 35): reading, refused text, and the shipped file against the schedule.</summary>
    public sealed class TutorialScriptJsonTests
    {
        private const string OneStep =
            "{\"formatVersion\":1,\"tutorials\":[{\"feature\":\"TutorialPickShooter\",\"steps\":[" +
            "{\"start\":\"LevelStart\",\"target\":\"QueueFront\",\"index\":1,\"end\":\"Tap\",\"text\":\"Tap.\"}," +
            "{\"start\":\"OnEvent\",\"startEvent\":\"SlotsFull\",\"target\":\"Board\",\"rectX\":2,\"rectY\":3,\"rectWidth\":4,\"rectHeight\":5," +
            "\"end\":\"Event\",\"endEvent\":\"ShooterParked\",\"ticks\":90,\"text\":\"Watch.\"}]}]," +
            "\"featureCards\":[{\"features\":[\"Lock\",\"Key\"],\"title\":\"Keys\",\"line\":\"Line.\"," +
            "\"picture\":[{\"sprite\":\"Key\",\"x\":-0.25,\"y\":0.5,\"size\":0.4,\"color\":\"#FF0000\",\"text\":\"3\"}]}]," +
            "\"boosterCards\":[{\"booster\":\"Hand\",\"title\":\"Hand\",\"line\":\"Pick.\"}]}";

        [Test]
        public void Read_EveryField_Mapped()
        {
            var script = TutorialScriptJson.Read(OneStep);

            var steps = script.Tutorials[0].Steps;
            Assert.AreEqual(Feature.TutorialPickShooter, script.Tutorials[0].Feature);
            Assert.AreEqual(StepStart.LevelStart, steps[0].Start);
            Assert.AreEqual(StepTargetKind.QueueFront, steps[0].Target.Kind);
            Assert.AreEqual(1, steps[0].Target.Index);
            Assert.AreEqual(StepEnd.Tap, steps[0].End);
            Assert.AreEqual("Tap.", steps[0].Text);
            Assert.AreEqual(StepStart.OnEvent, steps[1].Start);
            Assert.AreEqual(TutorialEvent.SlotsFull, steps[1].StartEvent);
            Assert.AreEqual(StepEnd.Event, steps[1].End);
            Assert.AreEqual(TutorialEvent.ShooterParked, steps[1].EndEvent);
            Assert.AreEqual(90, steps[1].Ticks);
            Assert.AreEqual(2, steps[1].Target.RectX);
            Assert.AreEqual(3, steps[1].Target.RectY);
            Assert.AreEqual(4, steps[1].Target.RectWidth);
            Assert.AreEqual(5, steps[1].Target.RectHeight);
            Assert.IsFalse(steps[1].Target.IsWholeBoard);

            var card = script.FeatureCards[0];
            CollectionAssert.AreEqual(new[] { Feature.Lock, Feature.Key }, card.Features);
            Assert.AreEqual("Keys", card.Title);
            Assert.AreEqual(PictureSprite.Key, card.Picture[0].Sprite);
            Assert.AreEqual(-0.25f, card.Picture[0].X);
            Assert.AreEqual(0.5f, card.Picture[0].Y);
            Assert.AreEqual(0.4f, card.Picture[0].Size, 1e-6f);
            Assert.AreEqual("#FF0000", card.Picture[0].ColorHex);
            Assert.AreEqual("3", card.Picture[0].Text);
            Assert.AreEqual(BoosterId.Hand, script.BoosterCards[0].Booster);
        }

        [TestCase("")]
        [TestCase("{\"formatVersion\":2}")]
        [TestCase("{\"tutorials\":[]}")]
        public void Read_NotTheFile_Throws(string json)
        {
            Assert.Throws<FormatException>(() => TutorialScriptJson.Read(json));
        }

        [TestCase("\"feature\":\"TutorialPickShooter\"", "\"feature\":\"Tutorial\"", "feature")]
        [TestCase("\"start\":\"LevelStart\"", "\"start\":\"Soon\"", "start")]
        [TestCase("\"target\":\"QueueFront\"", "\"target\":\"0\"", "target")]
        [TestCase("\"endEvent\":\"ShooterParked\"", "\"endEvent\":\"\"", "endEvent")]
        [TestCase("\"sprite\":\"Key\"", "\"sprite\":\"Dragon\"", "sprite")]
        [TestCase("\"booster\":\"Hand\"", "\"booster\":\"Hammer\"", "booster")]
        public void Read_UnknownName_ThrowsNamingTheEntry(string from, string to, string expected)
        {
            var exception = Assert.Throws<FormatException>(() => TutorialScriptJson.Read(OneStep.Replace(from, to)));

            StringAssert.Contains(expected, exception.Message);
        }

        // The shipped file: readable and valid against the D57 schedule (one card per element, Key and Lock shared).
        [Test]
        public void ShippedFile_ReadsAndValidates()
        {
            var script = TutorialScriptJson.Read(SimTestHelpers.ShippedTutorialJson());

            CollectionAssert.IsEmpty(script.Validate(UnlockSchedule.Default));
        }

        [Test]
        public void ShippedFile_StepsOfLevels1To3()
        {
            var script = TutorialScriptJson.Read(SimTestHelpers.ShippedTutorialJson());

            Assert.AreEqual(3, script.TutorialAt(UnlockSchedule.Default, 1).Steps.Count);
            Assert.AreEqual(4, script.TutorialAt(UnlockSchedule.Default, 2).Steps.Count);
            Assert.AreEqual(1, script.TutorialAt(UnlockSchedule.Default, 3).Steps.Count, "Module 38 follow-up: only the Slot row step");
            Assert.AreEqual(StepTargetKind.SlotRow, script.TutorialAt(UnlockSchedule.Default, 3).Steps[0].Target.Kind);
        }

        // Module 38 follow-up: the Slots-full step left level 3 and shows once in any campaign level.
        [Test]
        public void ShippedFile_SlotsFullStep_TapOnSlot0WhenTheSlotsFill()
        {
            var step = TutorialScriptJson.Read(SimTestHelpers.ShippedTutorialJson()).SlotsFullStep;

            Assert.IsNotNull(step);
            Assert.AreEqual(StepStart.OnEvent, step.Start);
            Assert.AreEqual(TutorialEvent.SlotsFull, step.StartEvent);
            Assert.AreEqual(StepTargetKind.Slot, step.Target.Kind);
            Assert.AreEqual(0, step.Target.Index);
            Assert.AreEqual(StepEnd.Tap, step.End);
            Assert.AreEqual("The slots are full! Send one back out before the next shooter lands.", step.Text);
        }

        [Test]
        public void Read_NoSlotsFullStep_Null()
        {
            Assert.IsNull(TutorialScriptJson.Read(OneStep).SlotsFullStep);
        }

        [Test]
        public void Read_SlotsFullStep_Mapped()
        {
            var json = OneStep.Replace("\"boosterCards\":",
                "\"slotsFullStep\":{\"start\":\"OnEvent\",\"startEvent\":\"SlotsFull\",\"target\":\"Slot\",\"index\":2,\"end\":\"Tap\",\"text\":\"Full.\"}," +
                "\"boosterCards\":");

            var step = TutorialScriptJson.Read(json).SlotsFullStep;

            Assert.AreEqual(StepStart.OnEvent, step.Start);
            Assert.AreEqual(TutorialEvent.SlotsFull, step.StartEvent);
            Assert.AreEqual(2, step.Target.Index);
            Assert.AreEqual("Full.", step.Text);
        }

        [Test]
        public void Read_SlotsFullStepUnknownEvent_Throws()
        {
            var json = OneStep.Replace("\"boosterCards\":",
                "\"slotsFullStep\":{\"start\":\"OnEvent\",\"startEvent\":\"Overflow\",\"target\":\"Slot\",\"end\":\"Tap\",\"text\":\"Full.\"}," +
                "\"boosterCards\":");

            Assert.Throws<FormatException>(() => TutorialScriptJson.Read(json));
        }

        [Test]
        public void Read_GamePieceParts_NamesAndCells()
        {
            var json = OneStep.Replace("{\"sprite\":\"Key\",\"x\":-0.25,\"y\":0.5,\"size\":0.4,\"color\":\"#FF0000\",\"text\":\"3\"}",
                "{\"sprite\":\"Snake\",\"size\":0.2,\"cells\":4},{\"sprite\":\"TubePocket\",\"size\":0.5,\"text\":\"x3\"}," +
                "{\"sprite\":\"LinkBar\",\"size\":0.4},{\"sprite\":\"BotBody\",\"size\":0.4},{\"sprite\":\"BotHidden\",\"size\":0.4}");

            var picture = TutorialScriptJson.Read(json).FeatureCards[0].Picture;

            Assert.AreEqual(PictureSprite.Snake, picture[0].Sprite);
            Assert.AreEqual(4, picture[0].Cells);
            Assert.AreEqual(PictureSprite.TubePocket, picture[1].Sprite);
            Assert.AreEqual(0, picture[1].Cells, "absent cells read 0");
            Assert.AreEqual(PictureSprite.LinkBar, picture[2].Sprite);
        }

        // Follow-up: game pieces drawn as the game draws them, not as plain squares or circles.
        [Test]
        public void ShippedFile_LinkedTubeAndSnakeCards_UseTheGamePieces()
        {
            var script = TutorialScriptJson.Read(SimTestHelpers.ShippedTutorialJson());

            var linked = CardOf(script, Feature.LinkedShooter).Picture;
            Assert.AreEqual(PictureSprite.LinkBar, linked[0].Sprite);
            Assert.IsTrue(PicturePart.IsBot(linked[1].Sprite) && PicturePart.IsBot(linked[2].Sprite));
            Assert.AreEqual(PictureSprite.TubePocket, CardOf(script, Feature.ShooterTube).Picture[0].Sprite);
            var snake = CardOf(script, Feature.Snake).Picture;
            Assert.AreEqual(1, snake.Count);
            Assert.AreEqual(PictureSprite.Snake, snake[0].Sprite);
            Assert.GreaterOrEqual(snake[0].Cells, TutorialScript.MinSnakeCells);
            foreach (var card in script.FeatureCards)
            {
                foreach (var part in card.Picture)
                {
                    Assert.AreNotEqual(PictureSprite.Square, part.Sprite, $"'{card.Title}' draws a plain square");
                }
            }
        }

        private static FeatureCard CardOf(TutorialScript script, Feature feature)
        {
            foreach (var card in script.FeatureCards)
            {
                foreach (var item in card.Features)
                {
                    if (item == feature)
                    {
                        return card;
                    }
                }
            }

            Assert.Fail($"No card for {feature}.");
            return null;
        }

        [Test]
        public void ShippedFile_EveryPictureFitsTheDefaultCardPool()
        {
            const int defaultFeaturePictureCapacity = 6;
            var script = TutorialScriptJson.Read(SimTestHelpers.ShippedTutorialJson());

            foreach (var card in script.FeatureCards)
            {
                Assert.LessOrEqual(card.Picture.Count, defaultFeaturePictureCapacity, card.Title);
            }

            foreach (var card in script.MapCards)
            {
                Assert.LessOrEqual(card.Picture.Count, defaultFeaturePictureCapacity, card.Title);
            }
        }

        // Module 36 (D70): the map cards of Daily rewards (4), Win Streak (9) and Pixel Pass (15).
        [Test]
        public void ShippedFile_MapCardsForDailyWinStreakPixelPass()
        {
            var script = TutorialScriptJson.Read(SimTestHelpers.ShippedTutorialJson());

            var cards = script.MapCardsUnlockedAt(UnlockSchedule.Default, UnlockSchedule.Default.LevelOf(Feature.PixelPass));
            Assert.AreEqual(3, script.MapCards.Count);
            Assert.AreEqual(3, cards.Count);
            Assert.AreEqual(Feature.DailyRewards, cards[0].Features[0]);
            Assert.AreEqual(Feature.WinStreak, cards[1].Features[0]);
            Assert.AreEqual(Feature.PixelPass, cards[2].Features[0]);
            Assert.AreEqual(4, UnlockSchedule.Default.LevelOf(Feature.DailyRewards));
            Assert.AreEqual(9, UnlockSchedule.Default.LevelOf(Feature.WinStreak));
            Assert.AreEqual(15, UnlockSchedule.Default.LevelOf(Feature.PixelPass));
        }

        [Test]
        public void Read_MapCards_Mapped()
        {
            var json = OneStep.Substring(0, OneStep.Length - 1) +
                ",\"mapCards\":[{\"features\":[\"WinStreak\"],\"title\":\"Streak\",\"line\":\"Win in a row.\"," +
                "\"picture\":[{\"sprite\":\"Chevron\",\"size\":0.3,\"color\":\"#FF8A3D\"}]}]}";

            var script = TutorialScriptJson.Read(json);

            Assert.AreEqual(1, script.MapCards.Count);
            Assert.AreEqual(Feature.WinStreak, script.MapCards[0].Features[0]);
            Assert.AreEqual("Streak", script.MapCards[0].Title);
            Assert.AreEqual(PictureSprite.Chevron, script.MapCards[0].Picture[0].Sprite);
        }

        [Test]
        public void Read_NoMapCards_Empty()
        {
            Assert.AreEqual(0, TutorialScriptJson.Read(OneStep).MapCards.Count);
        }
    }
}
