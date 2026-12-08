using System;
using LoopBlast.Meta;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    // Module 50: Level Select's nodes from the tier table and the progress, its grid and its picks.
    public sealed class LevelSelectPresenterTests
    {
        private const int Columns = 5;

        [Test]
        public void Nodes_EveryCampaignLevelWithItsTier()
        {
            var t = new UiTestSession();
            var presenter = new LevelSelectPresenter(t.Session, Columns);

            Assert.AreEqual(t.Tiers.LevelCount, presenter.LevelCount);
            Assert.AreEqual((t.Tiers.LevelCount + Columns - 1) / Columns, presenter.RowCount);
            for (var level = 1; level <= presenter.LevelCount; level++)
            {
                var node = presenter.NodeOf(level);
                Assert.AreEqual(level, node.Level);
                Assert.AreEqual(t.Tiers.TierOf(level), node.Tier, $"level {level}");
                Assert.AreEqual(MapPresenter.TierLabel(node.Tier), node.TierLabel);
                Assert.AreEqual(level.ToString(), node.NumberText);
            }
        }

        [Test]
        public void NodeOf_NewPlayer_Level1CurrentNothingWon()
        {
            var presenter = new LevelSelectPresenter(new UiTestSession().Session, Columns);

            Assert.IsTrue(presenter.NodeOf(1).IsCurrent);
            Assert.AreEqual(MapNodeState.Current, presenter.NodeOf(1).ImageState);
            Assert.IsFalse(presenter.NodeOf(1).IsWon);
            Assert.IsFalse(presenter.NodeOf(2).IsCurrent);
            Assert.AreEqual(MapNodeState.Won, presenter.NodeOf(2).ImageState, "a level beyond the current one is blue, never grey");
        }

        [Test]
        public void NodeOf_AfterThreeWins_WonBelowTheCurrentLevel()
        {
            var t = new UiTestSession();
            t.WinLevels(3);
            var presenter = new LevelSelectPresenter(t.Session, Columns);

            for (var level = 1; level <= 3; level++)
            {
                Assert.IsTrue(presenter.NodeOf(level).IsWon, $"level {level}");
                Assert.IsFalse(presenter.NodeOf(level).IsCurrent);
            }

            Assert.IsTrue(presenter.NodeOf(4).IsCurrent);
            Assert.IsFalse(presenter.NodeOf(4).IsWon);
            Assert.IsFalse(presenter.NodeOf(5).IsWon, "beyond the current level: no check");
            Assert.AreEqual(4, presenter.CurrentLevel);
        }

        // Every node asks for the current image or the won (blue) one, never the locked grey; on a Hard or Very Hard level
        // MapNodeStyle turns either into the tier's image (MapNodeStyleTests).
        [Test]
        public void NodeOf_EveryLevel_CurrentOrBlueNeverLocked()
        {
            var t = new UiTestSession();
            t.WinLevels(7);
            var presenter = new LevelSelectPresenter(t.Session, Columns);
            var hasTierLevel = false;
            for (var level = 1; level <= presenter.LevelCount; level++)
            {
                var node = presenter.NodeOf(level);
                hasTierLevel |= node.Tier != DifficultyTier.Normal;
                Assert.AreNotEqual(MapNodeState.Locked, node.ImageState, $"level {level}");
                Assert.AreEqual(node.IsCurrent ? MapNodeState.Current : MapNodeState.Won, node.ImageState, $"level {level}");
            }

            Assert.IsTrue(hasTierLevel, "the campaign has Hard and Very Hard levels");
        }

        [Test]
        public void NodeOf_CampaignComplete_EveryLevelWonNoneCurrent()
        {
            var t = new UiTestSession();
            t.WinLevels(t.Tiers.LevelCount);
            var presenter = new LevelSelectPresenter(t.Session, Columns);

            Assert.AreEqual(0, presenter.CurrentLevel);
            for (var level = 1; level <= presenter.LevelCount; level++)
            {
                Assert.IsTrue(presenter.NodeOf(level).IsWon);
                Assert.IsFalse(presenter.NodeOf(level).IsCurrent);
            }
        }

        [TestCase(1, 0, 0)]
        [TestCase(5, 0, 4)]
        [TestCase(6, 1, 0)]
        [TestCase(50, 9, 4)]
        public void RowAndColumn_FiveColumns(int level, int row, int column)
        {
            var presenter = new LevelSelectPresenter(new UiTestSession().Session, Columns);

            Assert.AreEqual(row, presenter.RowOf(level));
            Assert.AreEqual(column, presenter.ColumnOf(level));
        }

        [TestCase(1, true)]
        [TestCase(50, true)]
        [TestCase(0, false)]
        [TestCase(51, false)]
        public void TryPick_EveryCampaignLevelOnly(int level, bool isPicked)
        {
            var presenter = new LevelSelectPresenter(new UiTestSession().Session, Columns);

            Assert.AreEqual(isPicked, presenter.TryPick(level, out var picked));
            Assert.AreEqual(isPicked ? level : 0, picked);
        }

        [Test]
        public void NodeOf_OutsideTheCampaign_Throws()
        {
            var presenter = new LevelSelectPresenter(new UiTestSession().Session, Columns);

            Assert.Throws<ArgumentOutOfRangeException>(() => presenter.NodeOf(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => presenter.NodeOf(presenter.LevelCount + 1));
        }

        [Test]
        public void Ctor_NoColumns_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LevelSelectPresenter(new UiTestSession().Session, 0));
        }
    }
}
