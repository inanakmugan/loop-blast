using System.Collections.Generic;
using System.Linq;
using LoopBlast.Core;
using LoopBlast.EditorTools.ImageToLevel;
using LoopBlast.ImageToLevel;
using NUnit.Framework;
using static LoopBlast.Tests.ImageToLevel.ImageToLevelTestSupport;

namespace LoopBlast.Tests.ImageToLevel
{
    /// <summary>The loop's queue builder on the level editor's real QueueGenerator.</summary>
    public sealed class DraftQueueBuilderTests
    {
        private static CubeBoard Board() => LevelAssembly.BuildBoard(
            Grid("0000000000", "0000000000", "1111111111", "1111111111", "1111111111"),
            new List<NamedColor> { Master[0], Master[7] });

        private static QueueRequest Request(QueueProfile profile = QueueProfile.Mixed, int seed = 1) =>
            new QueueRequest("img_test", "Test", profile, seed, 3, 5, 4);

        [TestCase(QueueProfile.Mixed)]
        [TestCase(QueueProfile.ManySmall)]
        [TestCase(QueueProfile.FewLarge)]
        public void Build_EveryProfile_ValidLevel(QueueProfile profile)
        {
            var result = new DraftQueueBuilder().Build(Board(), Request(profile));

            Assert.IsTrue(result.Succeeded, result.Error);
            CollectionAssert.IsEmpty(LevelValidator.Validate(result.Level));
            Assert.AreEqual(3, result.Level.Queue.ColumnCount);
            Assert.AreEqual((5, 4), (result.Level.TrayCount, result.Level.SlotCount));
        }

        [Test]
        public void Build_SameSeed_SameQueue()
        {
            string Queue(int seed) => string.Join(" ", new DraftQueueBuilder().Build(Board(), Request(QueueProfile.Mixed, seed)).Level.Queue.Cells
                .Select(c => $"{c.Column}:{c.Row}:{c.Shooter.Color.Value}:{c.Shooter.Ammo}"));

            Assert.AreEqual(Queue(3), Queue(3));
        }

        [Test]
        public void Build_HiddenAndLinks_PassedToTheGenerator()
        {
            // 50 Cubes in tens: 5 Shooters in 3 columns; one linked pair of same-row neighbours, every back-row Shooter hidden.
            var request = new QueueRequest("img_test", "Test", QueueProfile.ManySmall, 1, 3, 5, 4, hiddenPercent: 100, linkCount: 1);

            var level = new DraftQueueBuilder().Build(Board(), request).Level;

            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
            Assert.AreEqual(1, level.Queue.Links.Count);
            Assert.IsTrue(level.Queue.Cells.Where(c => c.Row > 0).All(c => c.Shooter.Hidden));
            Assert.IsFalse(level.Queue.Cells.Where(c => c.Row == 0).Any(c => c.Shooter.Hidden));
        }

        [Test]
        public void Build_TooManyLinks_FailsWithTheGeneratorsMessage()
        {
            var request = new QueueRequest("img_test", "Test", QueueProfile.FewLarge, 1, 3, 5, 4, linkCount: 9);

            var result = new DraftQueueBuilder().Build(Board(), request);

            Assert.IsFalse(result.Succeeded);
            StringAssert.Contains("disjoint pairs", result.Error);
        }

        [Test]
        public void ToDraft_KeepsPaletteAndCells()
        {
            var draft = DraftQueueBuilder.ToDraft(Board(), Request());

            CollectionAssert.AreEqual(new[] { "red", "blue" }, draft.Palette.Select(p => p.Name).ToArray());
            Assert.AreEqual(1, draft[0, 4]);
            Assert.AreEqual("Test", draft.Name);
        }
    }
}
